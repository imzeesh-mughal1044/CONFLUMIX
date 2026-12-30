using System.Globalization;
using System.Data;
using System.Security.Claims;
using Npgsql;
using NpgsqlTypes;

namespace Conflumix.Api;

/// <summary>Seller-authorized, read-only source extraction for NPM-08 and DS-02.</summary>
public static class TroveSellerInsightsEndpoints
{
    private const int MaxProducts = 10000;
    private const int MaxOrders = 20000;
    private const int MaxItems = 50000;

    public static IEndpointRouteBuilder MapTroveSellerInsightsEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/seller/trove/insights", Get)
            .RequireAuthorization().RequireRateLimiting("seller");
        return app;
    }

    private static async Task<IResult> Get(
        HttpRequest request, ClaimsPrincipal principal, ProfileStore profiles,
        ConflumixDatabase db, IHttpClientFactory clients, IConfiguration configuration,
        CancellationToken ct)
    {
        var seller = await TroveProductEndpoints.ResolveSeller(principal, profiles, db, ct);
        if (seller.Error is not null) return seller.Error;
        var fromText = request.Query["from"].ToString();
        var toText = request.Query["to"].ToString();
        var category = request.Query["category"].ToString().Trim();
        var productText = request.Query["productId"].ToString();
        var status = request.Query["status"].ToString();
        if ((fromText.Length > 0 && !TryDate(fromText, out _)) ||
            (toText.Length > 0 && !TryDate(toText, out _)) ||
            category.Length > 120 ||
            (productText.Length > 0 && !Guid.TryParse(productText, out _)) ||
            status is not ("" or "all" or "published" or "draft" or "deactivated" or "archived" or "sold_out"))
            return Results.BadRequest(new { error = "Invalid analytical filters." });
        DateOnly? from = fromText.Length > 0 ? DateOnly.ParseExact(fromText, "yyyy-MM-dd", CultureInfo.InvariantCulture) : null;
        DateOnly? to = toText.Length > 0 ? DateOnly.ParseExact(toText, "yyyy-MM-dd", CultureInfo.InvariantCulture) : null;
        if (from > to || (from is not null && to is not null && to.Value.DayNumber - from.Value.DayNumber > 731))
            return Results.BadRequest(new { error = "Date range must be ordered and at most two years." });
        var productId = productText.Length > 0 ? Guid.Parse(productText) : (Guid?)null;
        var storeId = seller.Value!.Value.StoreId;
        if (db.DataSource is null) return Results.Json(new { status="unavailable", error="Database is not configured." }, statusCode:503);
        await using var connection = await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var snapshot = await connection.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct);
        await using (var readOnly = new NpgsqlCommand("SET TRANSACTION READ ONLY", connection, snapshot))
            await readOnly.ExecuteNonQueryAsync(ct);
        if (productId is not null)
        {
            await using var owner = new NpgsqlCommand("SELECT 1 FROM app.product_listing WHERE id=@product AND store_id=@store", connection, snapshot);
            owner.Parameters.AddWithValue("product", productId.Value);
            owner.Parameters.AddWithValue("store", storeId);
            if (await owner.ExecuteScalarAsync(ct) is null) return Results.NotFound();
        }
        var products = new List<object>();
        await using (var command = new NpgsqlCommand("""
            SELECT l.id,l.status,l.price,l.created_at,COALESCE(c.name,cc.name,'Uncategorized'),
              l.title,
              COALESCE(v.quantity,l.stock_quantity)
            FROM app.product_listing l
            LEFT JOIN ref.category c ON c.id=l.category_id
            LEFT JOIN app.seller_custom_category cc ON cc.id=l.custom_category_id
              AND EXISTS(SELECT 1 FROM app.seller_category_configuration cfg
                WHERE cfg.id=cc.configuration_id AND cfg.store_id=l.store_id)
            LEFT JOIN LATERAL (
              SELECT sum(stock_quantity)::int quantity FROM app.listing_variant
              WHERE listing_id=l.id AND is_active HAVING count(*)>0
            ) v ON true
            WHERE l.store_id=@store AND (@category='' OR COALESCE(c.name,cc.name,'Uncategorized')=@category)
              AND (@product IS NULL OR l.id=@product)
              AND (@status IN ('','all') OR
                (@status='published' AND l.status IN ('published','sold_out') AND COALESCE(v.quantity,l.stock_quantity)>0) OR
                (@status='sold_out' AND l.status IN ('published','sold_out') AND COALESCE(v.quantity,l.stock_quantity)=0) OR
                (@status NOT IN ('published','sold_out') AND l.status=@status))
            ORDER BY l.id LIMIT 10001
            """, connection, snapshot))
        {
            AddFilters(command, storeId, category, productId, status, from, to);
            await using var rows = await command.ExecuteReaderAsync(ct);
            while (await rows.ReadAsync(ct))
                products.Add(new { id=rows.GetGuid(0), status=rows.GetString(1),
                    price=rows.IsDBNull(2)?null:rows.GetDecimal(2).ToString(CultureInfo.InvariantCulture),
                    created_at=rows.GetDateTime(3).ToUniversalTime(), category=rows.GetString(4),
                    title=rows.GetString(5), stock=rows.IsDBNull(6)?(int?)null:rows.GetInt32(6) });
        }
        if (products.Count > MaxProducts) return TooLarge();
        var orders = new List<object>();
        await using (var command = new NpgsqlCommand("""
            SELECT o.id,o.status,o.placed_at,o.completed_at,o.payment_method,o.payment_state,
              o.subtotal,o.discount_total,COALESCE(o.delivery_charge,0),o.total,
              p.state,p.amount_minor,o.currency,p.currency
            FROM app.sales_order o
            LEFT JOIN app.payment p ON p.subject_type='trove_order' AND p.subject_id=o.id
            WHERE o.store_id=@store
              AND (@from IS NULL OR (o.placed_at AT TIME ZONE 'Asia/Karachi')::date>=@from)
              AND (@to IS NULL OR (o.placed_at AT TIME ZONE 'Asia/Karachi')::date<=@to)
              AND (@category='' OR EXISTS(SELECT 1 FROM app.sales_order_item i
                WHERE i.order_id=o.id AND i.category_name_snapshot=@category))
              AND (@product IS NULL OR EXISTS(SELECT 1 FROM app.sales_order_item i
                WHERE i.order_id=o.id AND i.listing_id=@product))
            ORDER BY o.placed_at DESC,o.id DESC LIMIT 20001
            """, connection, snapshot))
        {
            AddFilters(command, storeId, category, productId, status, from, to);
            await using var rows = await command.ExecuteReaderAsync(ct);
            while (await rows.ReadAsync(ct))
                orders.Add(new { id=rows.GetGuid(0), status=rows.GetString(1),
                    placed_at=rows.GetDateTime(2).ToUniversalTime(),
                    completed_at=rows.IsDBNull(3)?(DateTime?)null:rows.GetDateTime(3).ToUniversalTime(),
                    method=rows.IsDBNull(4)?null:rows.GetString(4), payment_state=rows.GetString(5),
                    subtotal=rows.GetDecimal(6).ToString(CultureInfo.InvariantCulture),
                    discount=rows.GetDecimal(7).ToString(CultureInfo.InvariantCulture),
                    shipping=rows.GetDecimal(8).ToString(CultureInfo.InvariantCulture),
                    total=rows.GetDecimal(9).ToString(CultureInfo.InvariantCulture),
                    payment_record_state=rows.IsDBNull(10)?null:rows.GetString(10),
                    amount_minor=rows.IsDBNull(11)?(long?)null:rows.GetInt64(11),
                    currency=rows.GetString(12).Trim(), payment_currency=rows.IsDBNull(13)?null:rows.GetString(13).Trim() });
        }
        if (orders.Count > MaxOrders) return TooLarge();
        var items = new List<object>();
        await using (var command = new NpgsqlCommand("""
            SELECT i.id,i.order_id,i.listing_id,COALESCE(i.category_name_snapshot,'Uncategorized'),
              i.quantity,i.unit_price
            FROM app.sales_order_item i JOIN app.sales_order o ON o.id=i.order_id
            WHERE o.store_id=@store
              AND (@from IS NULL OR (o.placed_at AT TIME ZONE 'Asia/Karachi')::date>=@from)
              AND (@to IS NULL OR (o.placed_at AT TIME ZONE 'Asia/Karachi')::date<=@to)
              AND (@category='' OR i.category_name_snapshot=@category)
              AND (@product IS NULL OR i.listing_id=@product)
            ORDER BY i.id LIMIT 50001
            """, connection, snapshot))
        {
            AddFilters(command, storeId, category, productId, status, from, to);
            await using var rows = await command.ExecuteReaderAsync(ct);
            while (await rows.ReadAsync(ct))
                items.Add(new { id=rows.GetGuid(0), order_id=rows.GetGuid(1),
                    product_id=rows.IsDBNull(2)?(Guid?)null:rows.GetGuid(2),
                    category=rows.GetString(3), quantity=rows.GetInt32(4),
                    unit_price=rows.GetDecimal(5).ToString(CultureInfo.InvariantCulture) });
        }
        if (items.Count > MaxItems) return TooLarge();
        var returns = new List<object>();
        await using (var command = new NpgsqlCommand("""
            SELECT r.id,r.order_id,i.listing_id,COALESCE(i.category_name_snapshot,'Uncategorized'),
              r.reason_code,r.status,r.quantity,r.restock_quantity,r.requested_at
            FROM app.return_request r JOIN app.sales_order o ON o.id=r.order_id
            JOIN app.sales_order_item i ON i.id=r.order_item_id
            WHERE o.store_id=@store
              AND (@from IS NULL OR (o.placed_at AT TIME ZONE 'Asia/Karachi')::date>=@from)
              AND (@to IS NULL OR (o.placed_at AT TIME ZONE 'Asia/Karachi')::date<=@to)
              AND (@category='' OR i.category_name_snapshot=@category)
              AND (@product IS NULL OR i.listing_id=@product)
            ORDER BY r.id LIMIT 20001
            """, connection, snapshot))
        {
            AddFilters(command, storeId, category, productId, status, from, to);
            await using var rows = await command.ExecuteReaderAsync(ct);
            while (await rows.ReadAsync(ct))
                returns.Add(new { id=rows.GetGuid(0), order_id=rows.GetGuid(1),
                    product_id=rows.IsDBNull(2)?(Guid?)null:rows.GetGuid(2),
                    category=rows.GetString(3), reason=rows.GetString(4), status=rows.GetString(5),
                    quantity=rows.GetInt32(6), restock_quantity=rows.IsDBNull(7)?(int?)null:rows.GetInt32(7),
                    requested_at=rows.GetDateTime(8).ToUniversalTime() });
        }
        if (returns.Count > MaxOrders) return TooLarge();
        var reviews = new List<object>();
        await using (var command = new NpgsqlCommand("""
            SELECT r.id,r.product_listing_id,r.rating,r.created_at
            FROM app.review r JOIN app.product_listing l ON l.id=r.product_listing_id
            WHERE l.store_id=@store AND r.mode='trove' AND r.status='published'
              AND (@product IS NULL OR r.product_listing_id=@product)
              AND (@category='' OR EXISTS(SELECT 1 FROM ref.category c
                WHERE c.id=l.category_id AND c.name=@category)
                OR EXISTS(SELECT 1 FROM app.seller_custom_category cc
                  JOIN app.seller_category_configuration cfg ON cfg.id=cc.configuration_id
                  WHERE cc.id=l.custom_category_id AND cfg.store_id=l.store_id AND cc.name=@category))
              AND (@from IS NULL OR (r.created_at AT TIME ZONE 'Asia/Karachi')::date>=@from)
              AND (@to IS NULL OR (r.created_at AT TIME ZONE 'Asia/Karachi')::date<=@to)
            ORDER BY r.id LIMIT 20001
            """, connection, snapshot))
        {
            AddFilters(command, storeId, category, productId, status, from, to);
            await using var rows = await command.ExecuteReaderAsync(ct);
            while (await rows.ReadAsync(ct))
                reviews.Add(new { id=rows.GetGuid(0), product_id=rows.GetGuid(1),
                    rating=rows.GetInt16(2), created_at=rows.GetDateTime(3).ToUniversalTime() });
        }
        if (reviews.Count > MaxOrders) return TooLarge();
        var refunds = new List<object>();
        await using (var command = new NpgsqlCommand("""
            SELECT f.id,f.order_id,f.state,f.amount_minor
            FROM app.trove_refund_resolution f JOIN app.sales_order o ON o.id=f.order_id
            WHERE o.store_id=@store
              AND (@from IS NULL OR (o.placed_at AT TIME ZONE 'Asia/Karachi')::date>=@from)
              AND (@to IS NULL OR (o.placed_at AT TIME ZONE 'Asia/Karachi')::date<=@to)
              AND (@category='' OR EXISTS(SELECT 1 FROM app.sales_order_item i
                WHERE i.order_id=o.id AND i.category_name_snapshot=@category))
              AND (@product IS NULL OR EXISTS(SELECT 1 FROM app.sales_order_item i
                WHERE i.order_id=o.id AND i.listing_id=@product))
            ORDER BY f.id LIMIT 20001
            """, connection, snapshot))
        {
            AddFilters(command, storeId, category, productId, status, from, to);
            await using var rows = await command.ExecuteReaderAsync(ct);
            while (await rows.ReadAsync(ct))
                refunds.Add(new { id=rows.GetGuid(0), order_id=rows.GetGuid(1),
                    state=rows.GetString(2), amount_minor=rows.GetInt64(3) });
        }
        if (refunds.Count > MaxOrders) return TooLarge();
        long currentReservedUnits;
        await using (var command = new NpgsqlCommand("""
            SELECT COALESCE(sum(i.quantity),0)::bigint
            FROM app.sales_order o JOIN app.sales_order_item i ON i.order_id=o.id
            WHERE o.store_id=@store AND o.status='pending' AND o.payment_state='pending_sandbox'
              AND o.inventory_restored_at IS NULL AND o.reservation_expires_at>now()
              AND (@category='' OR i.category_name_snapshot=@category)
              AND (@product IS NULL OR i.listing_id=@product)
            """, connection, snapshot))
        {
            AddFilters(command, storeId, category, productId, status, from, to);
            currentReservedUnits = (long)(await command.ExecuteScalarAsync(ct) ?? 0L);
        }
        await snapshot.CommitAsync(ct);
        return await TroveAnalyticsEndpoints.ForwardAsync(clients, configuration,
            "/v1/trove/seller-insights", new { products, orders, items, returns, reviews, refunds, current_reserved_units=currentReservedUnits,
                filters=new { from=fromText, to=toText, category, productId=productText,
                    status, timezone="Asia/Karachi" } }, ct);
    }

    private static bool TryDate(string text, out DateOnly result) =>
        DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out result);

    private static void AddFilters(NpgsqlCommand command, Guid store, string category,
        Guid? product, string status, DateOnly? from, DateOnly? to)
    {
        command.Parameters.AddWithValue("store", store);
        command.Parameters.AddWithValue("category", category);
        command.Parameters.Add("product", NpgsqlDbType.Uuid).Value=(object?)product??DBNull.Value;
        command.Parameters.AddWithValue("status", status);
        command.Parameters.Add("from", NpgsqlDbType.Date).Value=(object?)from??DBNull.Value;
        command.Parameters.Add("to", NpgsqlDbType.Date).Value=(object?)to??DBNull.Value;
    }

    private static IResult TooLarge() => Results.Json(
        new { status="unavailable", error="Analytical source exceeds the bounded request size. Narrow the date or product filters." },
        statusCode:503);
}
