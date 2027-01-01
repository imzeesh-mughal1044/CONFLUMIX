using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using Npgsql;
using NpgsqlTypes;

namespace Conflumix.Api;

// Read-only adapter. Business commands, payments and shared ingestion remain separate.
public static class TroveCommercialIntelligenceEndpoints
{
    public static void MapTroveCommercialIntelligenceEndpoints(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/seller/trove/intelligence", Get).RequireAuthorization().RequireRateLimiting(AnalyticsRateLimiting.Policy);

    public static bool ValidFilters(string status, string frequency, string category, string region) =>
        status is "all" or "published" or "sold_out" or "draft" or "deactivated" or "archived" &&
        frequency is "daily" or "weekly" or "monthly" && category.Length <= 120 && region.Length <= 120;

    private static async Task<IResult> Get(HttpContext context, ClaimsPrincipal principal, ProfileStore profiles,
        ConflumixDatabase db, IHttpClientFactory clients, IConfiguration config, CancellationToken ct)
    {
        context.Response.Headers.CacheControl = "private,no-store";
        var seller = await TroveProductEndpoints.ResolveSeller(principal, profiles, db, ct);
        if (seller.Error is not null) return seller.Error;
        var query = context.Request.Query;
        if (query.Any(q => q.Value.Count != 1 || q.Key is not ("from" or "to" or "productId" or "category" or "status" or "frequency" or "region"))) return Results.BadRequest();
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "Asia/Karachi"));
        var from = today.AddDays(-29); var to = today;
        if (query.TryGetValue("from", out var f) && !DateOnly.TryParseExact(f, "yyyy-MM-dd", out from) ||
            query.TryGetValue("to", out var t) && !DateOnly.TryParseExact(t, "yyyy-MM-dd", out to) ||
            from > to || to > today || to.DayNumber - from.DayNumber > 365) return Results.BadRequest();
        var productText = query["productId"].ToString();
        if (productText.Length > 0 && !Guid.TryParse(productText, out _)) return Results.BadRequest();
        var product = productText.Length > 0 ? Guid.Parse(productText) : (Guid?)null;
        var status = query["status"].FirstOrDefault() ?? "all";
        var frequency = query["frequency"].FirstOrDefault() ?? "daily";
        var category = query["category"].ToString(); var region = query["region"].ToString();
        if (!ValidFilters(status, frequency, category, region)) return Results.BadRequest();
        if (!config.GetValue<bool>("Intelligence:EngagementEnabled") || db.DataSource is null) return Unavailable();
        var start = new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(5)).ToUniversalTime();
        var end = new DateTimeOffset(to.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(5)).ToUniversalTime();
        var previous = start - (end - start);
        var source = new Dictionary<string, object>();
        await using (var connection = await db.DataSource.OpenObservedConnectionAsync(ct))
        await using (var tx = await connection.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, ct))
        {
            await using (var readOnly = new NpgsqlCommand("SET TRANSACTION READ ONLY", connection, tx)) await readOnly.ExecuteNonQueryAsync(ct);
            if (product is not null)
            {
                await using var owner = new NpgsqlCommand("SELECT 1 FROM app.product_listing WHERE id=@id AND store_id=@store", connection, tx);
                owner.Parameters.AddWithValue("id", product.Value); owner.Parameters.AddWithValue("store", seller.Value!.Value.StoreId);
                if (await owner.ExecuteScalarAsync(ct) is null) return Results.NotFound();
            }
            foreach (var (name, sql, limit) in Sources)
            {
                var rows = new List<JsonElement>();
                await using var cmd = new NpgsqlCommand(sql, connection, tx);
                cmd.Parameters.AddWithValue("store", seller.Value!.Value.StoreId);
                cmd.Parameters.AddWithValue("start", previous); cmd.Parameters.AddWithValue("end", end);
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    using var document = JsonDocument.Parse(reader.GetString(0)); rows.Add(document.RootElement.Clone());
                    if (rows.Count > limit) return Unavailable();
                }
                source[name] = rows;
            }
        } // No DB lease held while Python computes.
        source["start"] = start; source["end"] = end; source["observedThrough"] = DateTimeOffset.UtcNow;
        source["filters"] = new { productId = productText, category, status, frequency, region };
        return await TroveAnalyticsEndpoints.ForwardAsync(clients, config, "/v1/trove/commercial-intelligence", source, ct);
    }

    private static IResult Unavailable() => Results.Json(new { status = "unavailable", error = "Intelligence source unavailable or exceeds its safe bound. Narrow the period." }, statusCode: 503);

    private static readonly (string Name, string Sql, int Limit)[] Sources =
    [
        ("products", """
        SELECT row_to_json(x)::text FROM (
          SELECT p.id,p.title,p.status,p.price,p.currency,p.created_at,p.published_at,p.category_id,
            COALESCE(c.name,cc.name,'Uncategorized') category,
            COALESCE(v.stock,p.stock_quantity,0) stock,COALESCE(v.variants,'[]'::jsonb) variants,
            p.attributes || COALESCE(a.specs,'{}'::jsonb) specs,
            EXISTS(SELECT 1 FROM app.promotion pr WHERE pr.store_id=p.store_id AND pr.enabled
              AND (now() AT TIME ZONE 'Asia/Karachi')::date BETWEEN pr.start_date AND pr.end_date) active_promotion,
            (SELECT m.id FROM app.product_media m JOIN app.uploaded_asset a ON a.id=m.asset_id
             WHERE m.listing_id=p.id AND m.kind='image' AND a.deleted_at IS NULL AND a.bucket='product-media'
             ORDER BY m.is_primary DESC,m.sort_order,m.id LIMIT 1) media_id,
            (SELECT count(*) FROM app.saved_item WHERE product_listing_id=p.id) current_saves,
            (SELECT count(*) FROM app.cart_item ci JOIN app.cart cart ON cart.id=ci.cart_id
             WHERE ci.listing_id=p.id AND cart.status='active') current_cart_lines,
            (SELECT COALESCE(sum(i.quantity),0) FROM app.sales_order_item i JOIN app.sales_order o ON o.id=i.order_id
             WHERE i.listing_id=p.id AND o.status='pending' AND o.payment_state='pending_sandbox'
               AND o.inventory_restored_at IS NULL AND o.reservation_expires_at>now()) reserved,
            city.id location_id,city.name region
          FROM app.product_listing p LEFT JOIN ref.category c ON c.id=p.category_id
          LEFT JOIN app.seller_custom_category cc ON cc.id=p.custom_category_id
          LEFT JOIN LATERAL (SELECT sum(stock_quantity)::int stock,jsonb_agg(jsonb_build_object('id',id,'label',label,'stock',stock_quantity,'price',price)) variants
             FROM app.listing_variant WHERE listing_id=p.id AND is_active HAVING count(*)>0) v ON true
          LEFT JOIN LATERAL (SELECT jsonb_object_agg(definition_key,value) specs FROM app.product_attribute_value WHERE listing_id=p.id) a ON true
          LEFT JOIN ref.geo_location loc ON loc.id=p.location_id
          LEFT JOIN ref.geo_location city ON city.id=loc.id AND loc.type='settlement' AND loc.status='active'
          WHERE p.store_id=@store ORDER BY p.id LIMIT 2001
        ) x
        """, 2000),
        ("events", """
        SELECT row_to_json(x)::text FROM (
          SELECT e.id,e.entity_id product_id,e.event_type type,e.occurred_at AS "occurredAt",e.visitor_key visitor,e.source,e.impression_id AS "impressionId"
          FROM app.product_listing p JOIN app.marketplace_engagement_event e ON e.entity_type='product' AND e.entity_id=p.id
          WHERE p.store_id=@store AND e.occurred_at>=@start AND e.occurred_at<@end ORDER BY e.occurred_at,e.id LIMIT 20001
        ) x
        """, 20000),
        ("collection", "SELECT json_build_object('startedAt',started_at)::text FROM app.marketplace_engagement_collection WHERE singleton", 1),
        ("saves", """
        SELECT row_to_json(x)::text FROM (SELECT s.id,s.product_listing_id product_id,s.saved_at
          FROM app.saved_item s JOIN app.product_listing p ON p.id=s.product_listing_id
          WHERE p.store_id=@store AND s.saved_at>=@start AND s.saved_at<@end ORDER BY s.id LIMIT 20001) x
        """, 20000),
        ("sales", """
        SELECT row_to_json(x)::text FROM (
          SELECT i.id,i.listing_id product_id,i.variant_id,i.order_id,i.quantity,i.unit_price,i.subtotal,
            o.status,o.placed_at,o.completed_at,o.discount_total,o.subtotal order_subtotal,o.payment_state,
            p.state payment_record_state,p.amount_minor,o.total order_total,
            o.currency,p.currency payment_currency,
            (SELECT COALESCE(sum(amount_minor),0) FROM app.trove_refund_resolution f
             WHERE f.order_id=o.id AND f.state IN ('offline_recorded','provider_confirmed')) refund_minor,
            (SELECT COALESCE(sum(r.quantity),0) FROM app.return_request r WHERE r.order_item_id=i.id AND r.status='received') returned_units
          FROM app.sales_order_item i JOIN app.sales_order o ON o.id=i.order_id
          LEFT JOIN app.payment p ON p.subject_type='trove_order' AND p.subject_id=o.id
          WHERE o.store_id=@store AND o.placed_at>=@start AND o.placed_at<@end ORDER BY i.id LIMIT 50001
        ) x
        """, 50000),
        // Only public asking prices/specifications leave SQL; no competitor identity, engagement or sales.
        ("comparables", """
        SELECT row_to_json(x)::text FROM (
          SELECT p.id,p.category_id,p.currency,p.price,p.attributes || COALESCE(a.specs,'{}'::jsonb) specs
          FROM app.product_listing p JOIN app.store s ON s.id=p.store_id AND s.mode='trove' AND s.status='active'
          JOIN app.seller_profile profile ON profile.id=p.seller_profile_id
          JOIN app.app_user u ON u.id=profile.user_id AND u.status='active'
          JOIN app.seller_participation sp ON sp.seller_profile_id=p.seller_profile_id AND sp.mode='trove' AND sp.status='active'
          LEFT JOIN LATERAL (SELECT jsonb_object_agg(definition_key,value) specs FROM app.product_attribute_value WHERE listing_id=p.id) a ON true
          WHERE p.store_id<>@store AND p.status='published' AND p.published_at IS NOT NULL AND p.price>0 AND p.stock_quantity>0
            AND p.category_id IN (SELECT category_id FROM app.product_listing WHERE store_id=@store)
            AND NOT EXISTS(SELECT 1 FROM app.listing_variant WHERE listing_id=p.id AND is_active)
            AND NOT EXISTS(SELECT 1 FROM app.promotion pr WHERE pr.store_id=p.store_id AND pr.enabled
              AND (now() AT TIME ZONE 'Asia/Karachi')::date BETWEEN pr.start_date AND pr.end_date)
          ORDER BY p.id LIMIT 5001
        ) x
        """, 5000)
    ];
}
