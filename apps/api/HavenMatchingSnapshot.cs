using System.Text.Json;
using Npgsql;

namespace Conflumix.Api;

/// <summary>One evaluation, one REPEATABLE READ transaction. Never shared across cycles or users.</summary>
internal sealed class HavenMatchingSnapshot(NpgsqlConnection connection, NpgsqlTransaction transaction)
{
    private readonly HavenMatchingMemo memo = new();
    internal Task<HavenAttribute[]> Definitions(Guid category, CancellationToken ct) =>
        memo.Get(("definitions", category.ToString()), () => HavenRequirementValidation.Definitions(connection, transaction, category, ct));
    internal Task<Dictionary<Guid,HashSet<Guid>>> Tree(CancellationToken ct) =>
        memo.Get(("tree", ""), () => HavenMatchingSource.Descendants(connection, transaction, ct));
    internal Task<List<HavenMatchCandidate>> Candidates(string title, string mode, Guid[] categories, CancellationToken ct) =>
        // Full-text rank depends on the EXACT query, not its normalized matching title.
        memo.Get(("candidates", JsonSerializer.Serialize(new { title, mode, categories = categories.Order().ToArray() })),
            () => HavenMatchingSource.Candidates(connection, transaction, title, mode, categories, ct), rows=>rows.Count<=256);
    internal async Task<Dictionary<Guid,(string Fingerprint,JsonElement Evidence)>?> Priors(Guid need, CancellationToken ct) =>
        await memo.Get(("priors", need.ToString()), async () => {
            var rows = new Dictionary<Guid,(string,JsonElement)>();
            await using var query = new NpgsqlCommand("SELECT reuse_listing_id,fingerprint,evidence::text FROM app.haven_listing_opportunity WHERE need_id=@need AND mode='reuse' ORDER BY reuse_listing_id LIMIT 10001", connection, transaction);
            query.Parameters.AddWithValue("need", need);
            await using var reader = await query.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct)) rows.Add(reader.GetGuid(0), (reader.GetString(1), JsonSerializer.Deserialize<JsonElement>(reader.GetString(2))));
            return rows.Count>10000 ? null : rows;
        });
    internal Task<bool> Personal(Guid listing, CancellationToken ct) => memo.Get(("personal",listing.ToString()),async () => {
        await using var query = new NpgsqlCommand("SELECT owner_user_id IS NOT NULL FROM app.reuse_listing WHERE id=@id", connection, transaction);
        query.Parameters.AddWithValue("id",listing); return await query.ExecuteScalarAsync(ct) is true;
    });
    internal async Task<Dictionary<Guid,decimal?>> Geography(Guid? need, IEnumerable<HavenMatchCandidate> candidates, CancellationToken ct)
    {
        // Keep the original SQL and first-ID semantics; do not infer geographic compatibility in C#.
        var rows = candidates.ToArray();
        var key = JsonSerializer.Serialize(new { need, locations = rows.Where(x=>x.LocationId.HasValue).DistinctBy(x=>x.Id).OrderBy(x=>x.Id).Select(x=>new { x.Id,x.LocationId }) });
        return await memo.Get(("geography",key),()=>GeographicMatching.Scores(connection, transaction, need, rows, ct));
    }
    internal async Task Notify(Guid recipient,string title,string body,string entityType,Guid entity,string link,string dedupe,CancellationToken ct)
    {
        // Existing rows are only read, never rewritten. The database UNIQUE predicate remains authoritative.
        var existing = await memo.Get(("notifications",""),async () => {
            var keys = new HashSet<(Guid,string)>();
            await using var query = new NpgsqlCommand("SELECT recipient_user_id,dedupe_key FROM app.notification WHERE type_code='haven_listing_match' AND dedupe_key IS NOT NULL ORDER BY id LIMIT 10001",connection,transaction);
            await using var reader = await query.ExecuteReaderAsync(ct);
            while(await reader.ReadAsync(ct)) keys.Add((reader.GetGuid(0),reader.GetString(1)));
            // Above the cache bound, keep the original INSERT/ON CONFLICT path rather than truncate semantics.
            return keys.Count>10000 ? null : keys;
        });
        if(existing?.Contains((recipient,dedupe))==true)return;
        await NotificationEndpoints.Add(connection,transaction,recipient,"haven","haven_listing_match",title,body,entityType,entity,link,dedupe,ct);
        existing?.Add((recipient,dedupe));
    }
}

