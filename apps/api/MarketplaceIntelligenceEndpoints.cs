using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using NpgsqlTypes;

namespace Conflumix.Api;

// Browser events are observations only. Purchases/claims/completion never enter this endpoint.
public static class MarketplaceIntelligenceEndpoints
{
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record EngagementEvent(Guid Id, string EntityType, Guid EntityId, string Type,
        string Source, DateTimeOffset OccurredAt, Guid? ImpressionId);
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record EngagementBatch(Guid? BrowserId, EngagementEvent[] Events);
    public static readonly string[] EntityTypes = ["product", "reuse_listing", "task", "need", "resource"];
    public static readonly string[] Sources = ["search", "category", "homepage", "related", "saved", "discovery", "direct", "other"];
    public const int MaximumBatch = 24;
    public const int AttributionSeconds = 1800;
    public static string Marketplace(string entity) => entity switch
    { "product" => "trove", "reuse_listing" => "relay", "task" => "forge", "need" or "resource" => "haven", _ => "" };

    public static bool Valid(EngagementEvent e, DateTimeOffset now) =>
        e.Id != Guid.Empty && e.EntityId != Guid.Empty && EntityTypes.Contains(e.EntityType) &&
        Sources.Contains(e.Source) && e.Type is "impression" or "listing_click" or "detail_view" or "contact_initiation" &&
        e.OccurredAt >= now.AddMinutes(-5) && e.OccurredAt <= now.AddSeconds(30) &&
        (e.ImpressionId is null || e.ImpressionId != Guid.Empty && e.Type == "listing_click") &&
        (e.Type != "impression" || e.Source != "direct");

    public static void MapMarketplaceIntelligenceEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/intelligence/engagement/config", (IConfiguration config) =>
            Results.Ok(new { enabled = config.GetValue<bool>("Intelligence:EngagementEnabled"), batchSize = MaximumBatch,
                visibilityRatio = .5, visibilityMilliseconds = 1000, deduplicationSeconds = AttributionSeconds }));
        app.MapPost("/api/intelligence/engagement/events", Ingest)
            .RequireRateLimiting("engagement").WithMetadata(new RequestSizeLimitAttribute(16384));
        app.MapGet("/api/intelligence/entities/{entityType}/{entityId:guid}", Summary)
            .RequireAuthorization().RequireRateLimiting("seller");
    }

    private static IResult Unavailable() => Results.Json(new { status = "unavailable",
        error = "Shared engagement collection is not operational. Existing marketplace analytics remain separate." }, statusCode: 503);

    private static async Task<IResult> Ingest(EngagementBatch input, HttpContext context,
        ProfileStore profiles, ConflumixDatabase database, IConfiguration config, CancellationToken ct)
    {
        context.Response.Headers.CacheControl = "no-store";
        var now = DateTimeOffset.UtcNow;
        if (input.Events is null || input.Events.Length is < 1 or > MaximumBatch || input.Events.Any(e => e is null || !Valid(e, now)))
            return Results.BadRequest(new { error = "Invalid or oversized engagement batch." });
        // An invalid/expired bearer must never silently become anonymous traffic.
        if (context.Request.Headers.ContainsKey("Authorization") && context.User.Identity?.IsAuthenticated != true)
            return Results.Unauthorized();
        if (!config.GetValue<bool>("Intelligence:EngagementEnabled") || database.DataSource is null) return Unavailable();
        AuthProfile? profile = null;
        if (context.User.Identity?.IsAuthenticated == true)
        {
            profile = await profiles.EnsureAsync(context.User, ct);
            if (profile is not { Status: "active" }) return Results.Unauthorized();
        }
        if (profile is null && (input.BrowserId is null || input.BrowserId == Guid.Empty))
            return Results.BadRequest(new { error = "A first-party browser identifier is required for anonymous observations." });
        var visitor = profile is null ? $"a:{input.BrowserId}" : $"u:{profile.AccountId}";
        await using var connection = await database.DataSource.OpenObservedConnectionAsync(ct);
        await using var tx = await connection.BeginTransactionAsync(ct);
        try
        {
            await Context(connection, tx, profile?.AccountId, ct);
            // One lookup per distinct entity in the bounded batch, not one per event.
            var eligible = new Dictionary<(string, Guid), Entity?>();
            foreach (var e in input.Events)
                if (!eligible.ContainsKey((e.EntityType, e.EntityId)))
                    eligible[(e.EntityType, e.EntityId)] = await Resolve(connection, tx, e.EntityType, e.EntityId, profile?.AccountId, ct);
            foreach (var e in input.Events.OrderBy(e => e.Type == "impression" ? 0 : 1))
            {
                var entity = eligible[(e.EntityType, e.EntityId)];
                if (entity is null || !entity.Public || entity.Owned || e.Type == "contact_initiation" && !entity.Contact) continue;
                // Server receipt-time buckets prevent chosen historical timestamps bypassing counting windows.
                var window = e.Type == "listing_click" || e.Type == "contact_initiation" ? 5 : AttributionSeconds;
                var bucket = now.ToUnixTimeSeconds() / window;
                await using var insert = new NpgsqlCommand("""
                    INSERT INTO app.marketplace_engagement_event
                    (id,entity_type,entity_id,event_type,source,occurred_at,received_at,visitor_key,window_bucket,impression_id)
                    SELECT @id,@entity,@listing,@type,@source,@at,@now,@visitor,@bucket,
                        (SELECT observed.id FROM app.marketplace_engagement_event observed
                         WHERE @impression IS NOT NULL AND (observed.id=@impression OR
                           (NOT EXISTS(SELECT 1 FROM app.marketplace_engagement_event WHERE id=@impression)
                            AND observed.window_bucket=@impression_bucket))
                           AND observed.entity_type=@entity AND observed.entity_id=@listing
                           AND visitor_key=@visitor AND source=@source AND event_type='impression'
                           AND occurred_at<=@at AND occurred_at>=@at-interval '30 minutes'
                           AND NOT EXISTS(SELECT 1 FROM app.marketplace_engagement_event linked WHERE linked.impression_id=observed.id)
                         ORDER BY observed.occurred_at DESC LIMIT 1)
                    ON CONFLICT DO NOTHING
                    """, connection, tx);
                insert.Parameters.AddWithValue("id", e.Id);
                insert.Parameters.AddWithValue("entity", e.EntityType);
                insert.Parameters.AddWithValue("listing", e.EntityId);
                insert.Parameters.AddWithValue("type", e.Type);
                insert.Parameters.AddWithValue("source", e.Source);
                insert.Parameters.AddWithValue("at", e.OccurredAt.ToUniversalTime());
                insert.Parameters.AddWithValue("now", now);
                insert.Parameters.AddWithValue("visitor", visitor);
                insert.Parameters.AddWithValue("bucket", bucket);
                insert.Parameters.AddWithValue("impression_bucket", now.ToUnixTimeSeconds() / AttributionSeconds);
                insert.Parameters.Add("impression", NpgsqlDbType.Uuid).Value = e.ImpressionId is Guid imp ? imp : DBNull.Value;
                var inserted = await insert.ExecuteNonQueryAsync(ct);
                if (inserted == 0 && e.Type == "listing_click" && e.ImpressionId is not null)
                {
                    // A competing click can consume the one linked observation.
                    // Keep this distinct valid click unlinked; ID/window guards
                    // still prevent retries from creating another observation.
                    insert.Parameters["impression"].Value = DBNull.Value;
                    inserted = await insert.ExecuteNonQueryAsync(ct);
                }
                if (inserted > 0)
                {
                    await using var started = new NpgsqlCommand("INSERT INTO app.marketplace_engagement_collection(singleton,started_at) VALUES(true,@at) ON CONFLICT DO NOTHING", connection, tx);
                    started.Parameters.AddWithValue("at", input.Events.Min(item => item.OccurredAt).ToUniversalTime());
                    await started.ExecuteNonQueryAsync(ct);
                }
            }
            await tx.CommitAsync(ct);
        }
        catch (PostgresException error) when (error.SqlState is PostgresErrorCodes.UndefinedTable or PostgresErrorCodes.InsufficientPrivilege)
        { return Unavailable(); }
        // Uniform response prevents using ingestion to enumerate private entities/owners.
        return Results.NoContent();
    }

    private sealed record Entity(bool Public, bool Owned, bool Contact);

    internal static async Task<bool> CanObserve(NpgsqlConnection connection, NpgsqlTransaction tx,
        string kind, Guid id, Guid actor, CancellationToken ct)
    {
        var entity = await Resolve(connection, tx, kind, id, actor, ct);
        return entity is { Public: true, Owned: false };
    }

    private static async Task Context(NpgsqlConnection connection, NpgsqlTransaction tx, Guid? actor, CancellationToken ct)
    {
        await using var command = new NpgsqlCommand("SELECT set_config('app.haven_actor',@actor,true),set_config('app.haven_public','on',true)", connection, tx);
        command.Parameters.AddWithValue("actor", actor?.ToString() ?? "");
        await command.ExecuteNonQueryAsync(ct);
    }

    // Reuse exactly the public visibility rules, including active publishers/participation.
    private static async Task<Entity?> Resolve(NpgsqlConnection connection, NpgsqlTransaction tx,
        string kind, Guid id, Guid? actor, CancellationToken ct)
    {
        var sql = kind switch
        {
            "product" => """
                SELECT p.published_at IS NOT NULL AND p.status IN ('published','sold_out') AND s.status='active'
                  AND EXISTS(SELECT 1 FROM app.seller_participation sp WHERE sp.seller_profile_id=p.seller_profile_id AND sp.mode='trove' AND sp.status='active')
                  AND u.status='active',seller.user_id=@actor,false
                FROM app.product_listing p JOIN app.store s ON s.id=p.store_id
                JOIN app.seller_profile seller ON seller.id=p.seller_profile_id JOIN app.app_user u ON u.id=seller.user_id WHERE p.id=@id
                """,
            "reuse_listing" => """
                SELECT l.published_at IS NOT NULL AND l.status IN ('active','reserved','sold') AND u.status='active'
                  AND (l.owner_user_id IS NOT NULL OR EXISTS(SELECT 1 FROM app.seller_participation sp
                    JOIN app.store s ON s.seller_profile_id=sp.seller_profile_id AND s.mode='reuse' AND s.status='active'
                    WHERE sp.seller_profile_id=l.seller_profile_id AND sp.mode='reuse' AND sp.status='active')),
                  coalesce(l.owner_user_id,seller.user_id)=@actor,
                  l.owner_user_id IS NOT NULL AND l.status='active' AND EXISTS(
                    SELECT 1 FROM app.reuse_community_contact contact WHERE contact.listing_id=l.id
                      AND contact.consent_at IS NOT NULL AND
                      (nullif(contact.phone,'') IS NOT NULL OR nullif(contact.whatsapp,'') IS NOT NULL OR nullif(contact.email,'') IS NOT NULL))
                FROM app.reuse_listing l LEFT JOIN app.seller_profile seller ON seller.id=l.seller_profile_id
                JOIN app.app_user u ON u.id=coalesce(l.owner_user_id,seller.user_id) WHERE l.id=@id
                """,
            "task" => $"SELECT {TaskDiscoveryEndpoints.PublicWhere},t.owner_user_id=@actor,false FROM app.task t WHERE t.id=@id",
            "need" => $"""
                SELECT {HavenNeedEndpoints.Eligible},EXISTS(SELECT 1 FROM app.organization_member om
                  WHERE om.organization_id=o.id AND om.user_id=@actor AND om.status='active' AND om.role='owner'),false
                FROM app.donation_need n JOIN app.organization o ON o.id=n.organization_id WHERE n.id=@id
                """,
            "resource" => $"SELECT {HavenResourceEndpoints.Eligible},r.donor_user_id=@actor,false {HavenResourceEndpoints.Joins} WHERE r.id=@id",
            _ => ""
        };
        if (sql.Length == 0) return null;
        await using var command = new NpgsqlCommand(sql, connection, tx);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("actor", NpgsqlDbType.Uuid).Value = actor is Guid value ? value : DBNull.Value;
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? new Entity(!reader.IsDBNull(0) && reader.GetBoolean(0), !reader.IsDBNull(1) && reader.GetBoolean(1), reader.GetBoolean(2)) : null;
    }

    private static async Task<IResult> Summary(string entityType, Guid entityId, HttpRequest request,
        HttpContext context, ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase database,
        IConfiguration config, IHttpClientFactory clients, CancellationToken ct)
    {
        context.Response.Headers.CacheControl = "private,no-store";
        if (!EntityTypes.Contains(entityType) || entityId == Guid.Empty || request.Query.Any(q =>
            q.Key is not ("from" or "to" or "frequency") || q.Value.Count != 1 || q.Value.ToString().Length > 12)) return Results.BadRequest();
        if (!config.GetValue<bool>("Intelligence:EngagementEnabled") || database.DataSource is null) return Unavailable();
        var actor = await profiles.EnsureAsync(principal, ct);
        if (actor is not { Status: "active" }) return Results.Unauthorized();
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Karachi");
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zone).DateTime);
        DateOnly from = today.AddDays(-29), to = today;
        if (request.Query.TryGetValue("from", out var f) && !DateOnly.TryParseExact(f, "yyyy-MM-dd", out from) ||
            request.Query.TryGetValue("to", out var t) && !DateOnly.TryParseExact(t, "yyyy-MM-dd", out to) ||
            to < from || to > today || to.DayNumber - from.DayNumber > 365) return Results.BadRequest(new { error = "Choose a valid period of at most 366 days." });
        var frequency = request.Query["frequency"].ToString();
        if (frequency == "") frequency = "daily";
        if (frequency is not ("daily" or "weekly" or "monthly")) return Results.BadRequest();
        var start = new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue), zone.GetUtcOffset(from.ToDateTime(TimeOnly.MinValue))).ToUniversalTime();
        var end = new DateTimeOffset(to.AddDays(1).ToDateTime(TimeOnly.MinValue), zone.GetUtcOffset(to.AddDays(1).ToDateTime(TimeOnly.MinValue))).ToUniversalTime();
        var previousStart = start - (end - start);
        var events = new List<object>();
        DateTimeOffset? collectionStart;
        await using (var connection = await database.DataSource.OpenObservedConnectionAsync(ct))
        await using (var tx = await connection.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, ct))
        {
            await Context(connection, tx, actor.AccountId, ct);
            var entity = await Resolve(connection, tx, entityType, entityId, actor.AccountId, ct);
            if (entity?.Owned != true) return Results.NotFound();
            try
            {
                await using var metadata = new NpgsqlCommand("SELECT started_at FROM app.marketplace_engagement_collection WHERE singleton", connection, tx);
                collectionStart = await metadata.ExecuteScalarAsync(ct) is DateTime date ? new DateTimeOffset(DateTime.SpecifyKind(date, DateTimeKind.Utc)) : null;
                await using var command = new NpgsqlCommand("""
                    SELECT id,event_type,occurred_at,visitor_key,source,impression_id
                    FROM app.marketplace_engagement_event WHERE entity_type=@entity AND entity_id=@id
                      AND occurred_at>=@start AND occurred_at<@end ORDER BY occurred_at,id LIMIT 20001
                    """, connection, tx);
                command.Parameters.AddWithValue("entity", entityType);
                command.Parameters.AddWithValue("id", entityId);
                command.Parameters.AddWithValue("start", previousStart);
                command.Parameters.AddWithValue("end", end);
                await using var reader = await command.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct)) events.Add(new { id = reader.GetGuid(0).ToString(), type = reader.GetString(1),
                    occurredAt = reader.GetDateTime(2), visitor = reader.GetString(3), source = reader.GetString(4),
                    impressionId = reader.IsDBNull(5) ? null : reader.GetGuid(5).ToString() });
            }
            catch (PostgresException error) when (error.SqlState is PostgresErrorCodes.UndefinedTable or PostgresErrorCodes.InsufficientPrivilege) { return Unavailable(); }
        } // Release the bounded DB connection before calling Python.
        if (events.Count > 20000) return Unavailable();
        var options = config.GetSection(AnalyticsOptions.SectionName).Get<AnalyticsOptions>() ?? new();
        if (!Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var analyticsUri)) return Unavailable();
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(options.TimeoutSeconds, 1, 30)));
            using var response = await clients.CreateClient(ProductionDeployment.AnalyticsClient).PostAsJsonAsync(
                new Uri(analyticsUri, "/v1/shared/engagement-analysis"),
                new { marketplace = Marketplace(entityType), entityType, entityId = entityId.ToString(), start, end,
                    observedThrough = DateTimeOffset.UtcNow, collectionStartedAt = collectionStart ?? DateTimeOffset.UtcNow, frequency, events }, timeout.Token);
            if (!response.IsSuccessStatusCode) return Unavailable();
            return Results.Json(await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: timeout.Token));
        }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException or JsonException) { return Unavailable(); }
    }
}
