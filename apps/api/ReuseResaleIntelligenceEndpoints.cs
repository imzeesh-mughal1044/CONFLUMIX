using System.Security.Claims;
using System.Text.Json;
using Npgsql;

namespace Conflumix.Api;

// A read-only consumer of existing sources. No commerce or collection writes.
public static class ReuseResaleIntelligenceEndpoints
{
    public static bool ValidFilters(string frequency, string status, string condition) =>
        frequency is "daily" or "weekly" or "monthly" &&
        status is "all" or "active" or "draft" or "reserved" or "sold" or "removed" or "expired" or "transitioned" &&
        condition is "all" or "new" or "like_new" or "good" or "fair" or "needs_repair" or "refurbished";

    internal static async Task<IResult> Get(HttpContext http, ClaimsPrincipal principal, ProfileStore profiles,
        ConflumixDatabase database, IHttpClientFactory clients, IConfiguration configuration, CancellationToken ct)
    {
        http.Response.Headers.CacheControl = "private,no-store";
        var auth = await ReuseListingEndpoints.Authorize(principal, profiles, database, http, ct);
        if (auth.Error is not null) return auth.Error;
        var owner = auth.Value!.Value;
        var query = http.Request.Query;
        if (query.Any(q => q.Value.Count != 1 || q.Key is not ("from" or "to" or "listingId" or "category" or "condition" or "status" or "region" or "frequency"))) return Results.BadRequest();
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "Asia/Karachi"));
        var from = today.AddDays(-29); var to = today;
        if (query.TryGetValue("from", out var f) && !DateOnly.TryParseExact(f, "yyyy-MM-dd", out from) ||
            query.TryGetValue("to", out var t) && !DateOnly.TryParseExact(t, "yyyy-MM-dd", out to) ||
            from > to || to > today || to.DayNumber - from.DayNumber > 365) return Results.BadRequest();
        var listingText = query["listingId"].ToString();
        if (listingText.Length > 0 && !Guid.TryParse(listingText, out _)) return Results.BadRequest();
        var frequency = query["frequency"].FirstOrDefault() ?? "daily";
        var status = query["status"].FirstOrDefault() ?? "all";
        var condition = query["condition"].FirstOrDefault() ?? "all";
        var category = query["category"].ToString(); var region = query["region"].ToString();
        if (!ValidFilters(frequency, status, condition) || category.Length > 120 || region.Length > 120) return Results.BadRequest();
        if (!configuration.GetValue<bool>("Intelligence:EngagementEnabled") || database.DataSource is null) return Unavailable();
        var start = new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(5)).ToUniversalTime();
        var end = new DateTimeOffset(to.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(5)).ToUniversalTime();
        // This predicate is selected by server authorization, never accepted from the caller.
        var predicate = owner.Personal ? "l.owner_user_id=@owner AND l.seller_profile_id IS NULL" : "l.seller_profile_id=@seller AND l.owner_user_id IS NULL";
        var source = new Dictionary<string, object>();
        await using (var connection = await database.DataSource.OpenObservedConnectionAsync(ct))
        await using (var tx = await connection.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, ct))
        {
            await using (var ro = new NpgsqlCommand("SET TRANSACTION READ ONLY", connection, tx)) await ro.ExecuteNonQueryAsync(ct);
            if (listingText.Length > 0)
            {
                await using var check = new NpgsqlCommand($"SELECT 1 FROM app.reuse_listing l WHERE l.id=@id AND {predicate}", connection, tx);
                check.Parameters.AddWithValue("id", Guid.Parse(listingText)); check.Parameters.AddWithValue("owner", owner.UserId); check.Parameters.AddWithValue("seller", owner.SellerId);
                if (await check.ExecuteScalarAsync(ct) is null) return Results.NotFound();
            }
            foreach (var (name, sql, limit, professionalOnly) in Sources)
            {
                var rows = new List<JsonElement>();
                var proposalCount = 0;
                if (!professionalOnly || !owner.Personal)
                {
                    await using var cmd = new NpgsqlCommand(sql.Replace("/*OWNER*/", predicate), connection, tx);
                    cmd.Parameters.AddWithValue("owner", owner.UserId); cmd.Parameters.AddWithValue("seller", owner.SellerId);
                    cmd.Parameters.AddWithValue("store", owner.StoreId);
                    cmd.Parameters.AddWithValue("start", start - (end - start)); cmd.Parameters.AddWithValue("end", end);
                    await using var reader = await cmd.ExecuteReaderAsync(ct);
                    while (await reader.ReadAsync(ct))
                    {
                        using var doc = JsonDocument.Parse(reader.GetString(0));
                        if (name == "negotiations" && doc.RootElement.TryGetProperty("proposals", out var proposals) && proposals.ValueKind == JsonValueKind.Array)
                        {
                            proposalCount += proposals.GetArrayLength();
                            if (proposals.GetArrayLength() > 200 || proposalCount > 20000) return Unavailable();
                        }
                        if (name == "listings")
                        {
                            var row = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(doc.RootElement.GetRawText())!;
                            row["comparison_key"] = JsonSerializer.SerializeToElement(ReuseBenchmarkEndpoints.SpecificationKey(row["attributes"].GetRawText()));
                            rows.Add(JsonSerializer.SerializeToElement(row));
                        }
                        else rows.Add(doc.RootElement.Clone());
                        if (rows.Count > limit) return Unavailable();
                    }
                }
                source[name] = rows;
            }
        } // Release the bounded database lease before the authenticated Python call.
        source["model"] = owner.Personal ? "community" : "professional";
        source["start"] = start; source["end"] = end; source["observedThrough"] = DateTimeOffset.UtcNow;
        source["filters"] = new { listingId = listingText, category, condition, status, region, frequency };
        return await TroveAnalyticsEndpoints.ForwardAsync(clients, configuration, "/v1/reuse/resale-intelligence", source, ct);
    }

    private static IResult Unavailable() => Results.Json(new { status = "unavailable", error = "RELAY intelligence source is unavailable or exceeds its safe bound. Narrow the reporting period." }, statusCode: 503);
    private static readonly (string Name, string Sql, int Limit, bool ProfessionalOnly)[] Sources =
    [
        ("listings", """
        SELECT row_to_json(x)::text FROM (
          SELECT l.id,l.title,l.status,l.availability,l.asking_price,l.currency,l.condition,l.classification,l.quantity,
            l.brand,l.model,
            l.attributes - ARRAY(SELECT d.id::text FROM ref.category_attribute_definition d WHERE d.key='condition')
              - ARRAY(SELECT d.id::text FROM app.seller_custom_attribute_definition d WHERE d.key='condition') attributes,
            l.category_id,l.custom_category_id,l.created_at,l.published_at,
            COALESCE(c.name,cc.name,'Uncategorized') category,
            geo.id location_id,geo.name region,
            (SELECT count(*) FROM app.saved_item s WHERE s.reuse_listing_id=l.id) current_saves,
            (SELECT m.id FROM app.reuse_media m JOIN app.uploaded_asset a ON a.id=m.asset_id
              WHERE m.listing_id=l.id AND a.deleted_at IS NULL AND a.bucket='product-media' AND a.mime_type LIKE 'image/%'
              ORDER BY m.sort_order,m.id LIMIT 1) media_id
          FROM app.reuse_listing l LEFT JOIN ref.category c ON c.id=l.category_id
          LEFT JOIN app.seller_custom_category cc ON cc.id=l.custom_category_id
          LEFT JOIN ref.geo_location geo ON geo.id=l.location_id AND geo.type='settlement' AND geo.status='active'
          WHERE /*OWNER*/ ORDER BY l.id LIMIT 2001
        ) x
        """, 2000, false),
        ("collection", "SELECT json_build_object('startedAt',started_at)::text FROM app.marketplace_engagement_collection WHERE singleton", 1, false),
        ("events", """
        SELECT row_to_json(x)::text FROM (
          SELECT e.id,e.entity_id listing_id,e.event_type type,e.occurred_at AS "occurredAt",e.visitor_key visitor,e.source,e.impression_id AS "impressionId"
          FROM app.reuse_listing l JOIN app.marketplace_engagement_event e ON e.entity_type='reuse_listing' AND e.entity_id=l.id
          WHERE /*OWNER*/ AND e.occurred_at>=@start AND e.occurred_at<@end
          ORDER BY e.occurred_at,e.id LIMIT 20001
        ) x
        """, 20000, false),
        ("saves", """
        SELECT row_to_json(x)::text FROM (SELECT s.id,s.reuse_listing_id listing_id,s.saved_at
          FROM app.saved_item s JOIN app.reuse_listing l ON l.id=s.reuse_listing_id
          WHERE /*OWNER*/ AND s.saved_at>=@start AND s.saved_at<@end ORDER BY s.id LIMIT 20001) x
        """, 20000, false),
        ("negotiations", """
        SELECT row_to_json(x)::text FROM (
          SELECT n.id,n.listing_id,n.status,n.created_at,n.asking_price_snapshot,n.accepted_offer_id,
            o.amount accepted_amount,o.created_at accepted_proposal_at,
            (SELECT min(e.created_at) FROM app.reuse_negotiation_event e WHERE e.negotiation_id=n.id AND e.action='accepted') accepted_at,
            (SELECT jsonb_agg(jsonb_build_object('id',p.id,'kind',p.kind,'status',p.status,'amount',p.amount,'currency',p.currency,'created_at',p.created_at,'responded_at',p.responded_at) ORDER BY p.sequence)
              FROM (SELECT * FROM app.reuse_offer WHERE negotiation_id=n.id ORDER BY sequence LIMIT 201) p) proposals,
            (SELECT min(e.created_at) FROM app.reuse_negotiation_event e WHERE e.negotiation_id=n.id AND e.action IN ('accepted','rejected','withdrawn','expired','cancelled')) resolved_at
          FROM app.reuse_negotiation n JOIN app.reuse_listing l ON l.id=n.listing_id LEFT JOIN app.reuse_offer o ON o.id=n.accepted_offer_id
          WHERE /*OWNER*/ AND n.seller_user_id=@owner ORDER BY n.id LIMIT 10001
        ) x
        """, 10000, true),
        ("reservations", """
        SELECT row_to_json(x)::text FROM (
          SELECT r.id,r.listing_id,r.offer_id,r.status,r.created_at,r.expires_at,r.released_at,r.source
          FROM app.reuse_reservation r JOIN app.reuse_listing l ON l.id=r.listing_id
          WHERE /*OWNER*/ AND r.seller_user_id=@owner ORDER BY r.id LIMIT 10001
        ) x
        """, 10000, true),
        ("transactions", """
        SELECT row_to_json(x)::text FROM (
          SELECT t.id,t.listing_id,t.reservation_id,t.offer_id,t.status,t.created_at,t.completed_at,t.agreed_price,
            t.original_asking_price,t.quantity,t.currency,t.payment_state,t.payment_method,t.delivery_charge,t.condition_snapshot,
            p.state payment_record_state,p.currency payment_currency,p.amount_minor,t.total,
            (SELECT COALESCE(sum(f.amount_minor),0) FROM app.reuse_refund_resolution f
              WHERE f.transaction_id=t.id AND f.state IN ('offline_recorded','provider_confirmed')) refund_minor
          FROM app.reuse_transaction t JOIN app.reuse_listing l ON l.id=t.listing_id
          LEFT JOIN app.payment p ON p.subject_type='reuse_transaction' AND p.subject_id=t.id
          WHERE /*OWNER*/ AND t.seller_user_id=@owner AND t.store_id=@store ORDER BY t.id LIMIT 10001
        ) x
        """, 10000, true)
    ];
}
