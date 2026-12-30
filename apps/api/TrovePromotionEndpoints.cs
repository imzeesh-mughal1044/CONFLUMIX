using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Npgsql;
using NpgsqlTypes;
using SellerContext = Conflumix.Api.TroveProductEndpoints.SellerContext;

namespace Conflumix.Api;

public static class TrovePromotionEndpoints
{
    private const int MaxSelection = 100;
    private sealed record PromotionWrite(Guid Id, int Version, string Name, string DiscountType, decimal DiscountValue,
        Guid[] ProductIds, Guid[] CategoryIds, DateOnly StartDate, DateOnly EndDate, bool Enabled, string? PreviewToken);
    private sealed record ProductRow(Guid Id, string Title, string? Sku, decimal Price, int Quantity, string Status, int Version,
        Guid? CategoryId, string Category, Guid? MediaId);
    private sealed record PromotionRow(Guid Id, Guid StoreId, string Name, string DiscountType, decimal DiscountValue,
        DateOnly StartDate, DateOnly EndDate, bool Enabled, int Version, DateTime CreatedAt, DateTime UpdatedAt,
        Guid[] ProductIds, Guid[] CategoryIds);
    private sealed record Conflict(Guid Id, string Name, Guid[] ProductIds, DateOnly StartDate, DateOnly EndDate);

    public static void MapTrovePromotionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/seller/trove/promotions").RequireAuthorization().RequireRateLimiting("seller");
        group.MapGet("", List);
        group.MapGet("/eligible-products", EligibleProducts);
        group.MapGet("/analytics", Analytics);
        group.MapPost("/preview", Preview);
        group.MapPost("", Create);
        group.MapGet("/{id:guid}", Get);
        group.MapPut("/{id:guid}", Update);
        group.MapPost("/{id:guid}/cancel", Cancel);
        group.MapGet("/{id:guid}/history", History);
    }

    private static async Task<IResult> List(HttpRequest request, ClaimsPrincipal principal, ProfileStore profiles,
        ConflumixDatabase db, CancellationToken ct)
    {
        var seller = await TroveProductEndpoints.ResolveSeller(principal, profiles, db, ct);
        if (seller.Error is not null) return seller.Error;
        var search = request.Query["search"].ToString().Trim();
        if (search.Length > 80) return Bad("Search cannot exceed 80 characters.");
        var page = int.TryParse(request.Query["page"], out var p) ? Math.Clamp(p, 1, 10000) : 1;
        var size = int.TryParse(request.Query["pageSize"], out var s) ? Math.Clamp(s, 1, 100) : 20;
        await using var connection = await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = "select id from app.promotion where store_id=@store and (@search='' or name ilike @pattern) order by created_at desc,id desc limit @limit offset @offset";
        command.Parameters.AddWithValue("store", seller.Value!.Value.StoreId);
        command.Parameters.AddWithValue("search", search);
        command.Parameters.AddWithValue("pattern", $"%{search}%");
        command.Parameters.AddWithValue("limit", size);
        command.Parameters.AddWithValue("offset", (page - 1) * size);
        var ids = new List<Guid>();
        await using (var reader = await command.ExecuteReaderAsync(ct))
            while (await reader.ReadAsync(ct)) ids.Add(reader.GetGuid(0));
        var rows = new List<object>();
        foreach (var id in ids)
            if (await Read(connection, null, seller.Value.Value.StoreId, id, ct) is { } row) rows.Add(Response(row));
        return Results.Ok(new { items = rows, page, pageSize = size, hasMore = rows.Count == size });
    }

    private static async Task<IResult> Get(Guid id, ClaimsPrincipal principal, ProfileStore profiles,
        ConflumixDatabase db, CancellationToken ct)
    {
        var seller = await TroveProductEndpoints.ResolveSeller(principal, profiles, db, ct);
        if (seller.Error is not null) return seller.Error;
        await using var connection = await db.DataSource!.OpenObservedConnectionAsync(ct);
        var row = await Read(connection, null, seller.Value!.Value.StoreId, id, ct);
        return row is null ? Results.NotFound() : Results.Ok(Response(row));
    }

    private static async Task<IResult> EligibleProducts(HttpRequest request, ClaimsPrincipal principal, ProfileStore profiles,
        ConflumixDatabase db, CancellationToken ct)
    {
        var seller = await TroveProductEndpoints.ResolveSeller(principal, profiles, db, ct);
        if (seller.Error is not null) return seller.Error;
        var search = request.Query["search"].ToString().Trim();
        if (search.Length > 80) return Bad("Search cannot exceed 80 characters.");
        var page = int.TryParse(request.Query["page"], out var p) ? Math.Clamp(p, 1, 10000) : 1;
        await using var connection = await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            select p.id,p.title,p.sku,p.price,p.stock_quantity,p.status,p.version,p.category_id,
                   coalesce(c.name,cc.name,'Uncategorized'),m.id,p.section_id,s.name
            from app.product_listing p
            left join ref.category c on c.id=p.category_id
            left join app.seller_custom_category cc on cc.id=p.custom_category_id
            left join app.product_media m on m.listing_id=p.id and m.is_primary
            left join app.shop_section s on s.id=p.section_id and s.store_id=p.store_id
            where p.store_id=@store and p.seller_profile_id=@seller
              and (@search='' or p.title ilike @pattern or coalesce(p.sku,'') ilike @pattern)
            order by s.sort_order nulls last,s.name nulls last,p.title,p.id limit 101 offset @offset;
            """;
        command.Parameters.AddWithValue("store", seller.Value!.Value.StoreId);
        command.Parameters.AddWithValue("seller", seller.Value.Value.SellerId);
        command.Parameters.AddWithValue("search", search);
        command.Parameters.AddWithValue("pattern", $"%{search}%");
        command.Parameters.AddWithValue("offset", (page - 1) * 100);
        var rows = new List<object>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var id = reader.GetGuid(0);
            var status = reader.GetString(5);
            rows.Add(new { id, title = reader.GetString(1), sku = reader.IsDBNull(2) ? null : reader.GetString(2),
                price = reader.IsDBNull(3) ? (decimal?)null : reader.GetDecimal(3),
                quantity = reader.IsDBNull(4) ? (int?)null : reader.GetInt32(4), status,
                version = reader.GetInt32(6), categoryId = reader.IsDBNull(7) ? (Guid?)null : reader.GetGuid(7),
                category = reader.GetString(8), imageUrl = reader.IsDBNull(9) ? null : $"/api/trove/products/{id}/images/{reader.GetGuid(9)}",
                sectionId = reader.IsDBNull(10) ? (Guid?)null : reader.GetGuid(10),
                sectionName = reader.IsDBNull(11) ? "Other listings" : reader.GetString(11),
                eligible = status == "published" && !reader.IsDBNull(3) && reader.GetDecimal(3) > 0,
                reason = status == "published" ? null : "Only published products can participate." });
        }
        return Results.Ok(new { items = rows.Take(100), page, pageSize = 100, hasMore = rows.Count > 100 });
    }

    private static async Task<IResult> Preview(PromotionWrite request, ClaimsPrincipal principal, ProfileStore profiles,
        ConflumixDatabase db, CancellationToken ct)
    {
        var seller = await TroveProductEndpoints.ResolveSeller(principal, profiles, db, ct);
        if (seller.Error is not null) return seller.Error;
        if (Validate(request) is { } error) return Bad(error);
        await using var connection = await db.DataSource!.OpenObservedConnectionAsync(ct);
        return await BuildPreview(connection, null, seller.Value!.Value, request, ct);
    }

    private static async Task<IResult> Create(PromotionWrite request, ClaimsPrincipal principal, ProfileStore profiles,
        ConflumixDatabase db, CancellationToken ct) => await Save(null, request, principal, profiles, db, ct);

    private static async Task<IResult> Update(Guid id, PromotionWrite request, ClaimsPrincipal principal, ProfileStore profiles,
        ConflumixDatabase db, CancellationToken ct) => await Save(id, request, principal, profiles, db, ct);

    private static async Task<IResult> Save(Guid? routeId, PromotionWrite request, ClaimsPrincipal principal,
        ProfileStore profiles, ConflumixDatabase db, CancellationToken ct)
    {
        var seller = await TroveProductEndpoints.ResolveSeller(principal, profiles, db, ct);
        if (seller.Error is not null) return seller.Error;
        if (Validate(request) is { } error) return Bad(error);
        if (routeId.HasValue && routeId.Value != request.Id) return Bad("Promotion identifier mismatch.");
        if (string.IsNullOrWhiteSpace(request.PreviewToken)) return Bad("Preview this promotion before confirming it.");
        await using var connection = await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx = await connection.BeginTransactionAsync(ct);
        await LockStore(connection, tx, seller.Value!.Value.StoreId, ct);
        var old = await Read(connection, tx, seller.Value.Value.StoreId, request.Id, ct);
        if (routeId.HasValue && old is null) return Results.NotFound();
        if (!routeId.HasValue && old is not null)
            return old.StoreId == seller.Value.Value.StoreId ? Results.Ok(new { promotion = Response(old), alreadyCreated = true }) : Results.Conflict();
        if (old is not null && old.Version != request.Version) return Results.Conflict(new { error = "The promotion changed. Preview it again." });
        if (old is not null && (!old.Enabled || old.EndDate < LocalToday())) return Results.Conflict(new { error = "Cancelled or expired promotions cannot be edited." });
        var evaluation = await Evaluate(connection, tx, seller.Value.Value, request, ct);
        if (evaluation.Error is not null) return evaluation.Error;
        if (evaluation.Token != request.PreviewToken) return Results.Conflict(new { error = "The promotion preview is stale. Generate a new preview." });
        if (request.Enabled && evaluation.Conflicts.Count > 0) return Results.Conflict(new { error = "The schedule overlaps another enabled promotion.", conflicts = evaluation.Conflicts });
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = tx;
            command.CommandText = old is null
                ? "insert into app.promotion(id,store_id,name,discount_type,discount_value,start_date,end_date,enabled,created_by) values(@id,@store,@name,@type,@value,@start,@end,@enabled,@actor)"
                : "update app.promotion set name=@name,discount_type=@type,discount_value=@value,start_date=@start,end_date=@end,enabled=@enabled,version=version+1,updated_at=now() where id=@id and store_id=@store and version=@version";
            command.Parameters.AddWithValue("id", request.Id); command.Parameters.AddWithValue("store", seller.Value.Value.StoreId);
            command.Parameters.AddWithValue("name", request.Name.Trim()); command.Parameters.AddWithValue("type", request.DiscountType);
            command.Parameters.AddWithValue("value", request.DiscountValue);
            command.Parameters.Add("start", NpgsqlDbType.Date).Value = request.StartDate;
            command.Parameters.Add("end", NpgsqlDbType.Date).Value = request.EndDate;
            command.Parameters.AddWithValue("enabled", request.Enabled);
            if (old is null) command.Parameters.AddWithValue("actor", seller.Value.Value.UserId);
            else command.Parameters.AddWithValue("version", request.Version);
            if (await command.ExecuteNonQueryAsync(ct) != 1) return Results.Conflict(new { error = "The promotion changed." });
        }
        if (old is not null)
        {
            await using var delete = connection.CreateCommand(); delete.Transaction = tx;
            delete.CommandText = "delete from app.promotion_scope where promotion_id=@id and store_id=@store";
            delete.Parameters.AddWithValue("id", request.Id); delete.Parameters.AddWithValue("store", seller.Value.Value.StoreId);
            await delete.ExecuteNonQueryAsync(ct);
        }
        foreach (var id in request.ProductIds.Distinct()) await InsertScope(connection, tx, request.Id, seller.Value.Value.StoreId, id, null, ct);
        foreach (var id in request.CategoryIds.Distinct()) await InsertScope(connection, tx, request.Id, seller.Value.Value.StoreId, null, id, ct);
        await Audit(connection, tx, seller.Value.Value, request.Id, old is null ? "created" : "updated", old, request, ct);
        await tx.CommitAsync(ct);
        var saved = await Read(connection, null, seller.Value.Value.StoreId, request.Id, ct);
        return old is null ? Results.Created($"/api/seller/trove/promotions/{request.Id}", Response(saved!)) : Results.Ok(Response(saved!));
    }

    private static async Task<IResult> Cancel(Guid id, CancelRequest request, ClaimsPrincipal principal, ProfileStore profiles,
        ConflumixDatabase db, CancellationToken ct)
    {
        var seller = await TroveProductEndpoints.ResolveSeller(principal, profiles, db, ct);
        if (seller.Error is not null) return seller.Error;
        await using var connection = await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx = await connection.BeginTransactionAsync(ct);
        await LockStore(connection, tx, seller.Value!.Value.StoreId, ct);
        var old = await Read(connection, tx, seller.Value.Value.StoreId, id, ct);
        if (old is null) return Results.NotFound();
        if (!old.Enabled) return Results.Ok(new { promotion = Response(old), alreadyCancelled = true });
        if (request.Version != old.Version) return Results.Conflict(new { error = "The promotion changed. Refresh before cancelling." });
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = tx;
            command.CommandText = "update app.promotion set enabled=false,version=version+1,updated_at=now() where id=@id and store_id=@store and version=@version";
            command.Parameters.AddWithValue("id", id); command.Parameters.AddWithValue("store", seller.Value.Value.StoreId);
            command.Parameters.AddWithValue("version", request.Version);
            if (await command.ExecuteNonQueryAsync(ct) != 1) return Results.Conflict();
        }
        await Audit(connection, tx, seller.Value.Value, id, "cancelled", old, new { enabled = false }, ct);
        await tx.CommitAsync(ct);
        return Results.Ok(new { promotion = Response((await Read(connection, null, seller.Value.Value.StoreId, id, ct))!), alreadyCancelled = false });
    }

    private sealed record CancelRequest(int Version);

    private static async Task<IResult> Analytics(ClaimsPrincipal principal, ProfileStore profiles,
        ConflumixDatabase db, IHttpClientFactory clients, IConfiguration configuration, CancellationToken ct)
    {
        var seller = await TroveProductEndpoints.ResolveSeller(principal, profiles, db, ct);
        if (seller.Error is not null) return seller.Error;
        await using var connection = await db.DataSource!.OpenObservedConnectionAsync(ct);
        var promotions = new List<object>();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                select id,name,discount_type,discount_value,start_date,end_date,enabled,created_at
                from app.promotion where store_id=@store order by created_at desc,id desc limit 501;
                """;
            command.Parameters.AddWithValue("store", seller.Value!.Value.StoreId);
            await using var reader = await command.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct)) promotions.Add(new { id = reader.GetGuid(0), name = reader.GetString(1),
                discount_type = reader.GetString(2), discount_value = reader.GetDecimal(3),
                start_date = reader.GetFieldValue<DateOnly>(4), end_date = reader.GetFieldValue<DateOnly>(5),
                enabled = reader.GetBoolean(6), created_at = reader.GetDateTime(7) });
        }
        var scopes = new List<object>();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                select scope.promotion_id,scope.product_listing_id,scope.category_id
                from app.promotion_scope scope join app.promotion promotion on promotion.id=scope.promotion_id
                where promotion.store_id=@store and scope.store_id=@store
                order by scope.promotion_id,scope.id limit 5001;
                """;
            command.Parameters.AddWithValue("store", seller.Value!.Value.StoreId);
            await using var reader = await command.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct)) scopes.Add(new { promotion_id = reader.GetGuid(0),
                product_id = reader.IsDBNull(1) ? (Guid?)null : reader.GetGuid(1),
                category_id = reader.IsDBNull(2) ? (Guid?)null : reader.GetGuid(2) });
        }
        var products = new List<object>();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                select p.id,p.title,p.price,p.category_id,coalesce(c.name,cc.name,'Uncategorized'),p.status
                from app.product_listing p left join ref.category c on c.id=p.category_id
                left join app.seller_custom_category cc on cc.id=p.custom_category_id
                where p.store_id=@store and p.seller_profile_id=@seller
                order by p.id limit 1001;
                """;
            command.Parameters.AddWithValue("store", seller.Value!.Value.StoreId);
            command.Parameters.AddWithValue("seller", seller.Value.Value.SellerId);
            await using var reader = await command.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct)) products.Add(new { id = reader.GetGuid(0), title = reader.GetString(1),
                price = reader.IsDBNull(2) ? (decimal?)null : reader.GetDecimal(2),
                category_id = reader.IsDBNull(3) ? (Guid?)null : reader.GetGuid(3),
                category = reader.GetString(4), status = reader.GetString(5) });
        }
        if (promotions.Count > 500 || scopes.Count > 5000 || products.Count > 1000)
            return Results.Json(new { status = "unavailable", reason = "Promotion analytics dataset exceeds the supported limit." }, statusCode: 503);
        return await TroveAnalyticsEndpoints.ForwardAsync(clients, configuration, "/v1/trove/promotion-analysis",
            new { promotions, scopes, products }, ct);
    }

    private static async Task<IResult> History(Guid id, ClaimsPrincipal principal, ProfileStore profiles,
        ConflumixDatabase db, CancellationToken ct)
    {
        var seller = await TroveProductEndpoints.ResolveSeller(principal, profiles, db, ct);
        if (seller.Error is not null) return seller.Error;
        await using var connection = await db.DataSource!.OpenObservedConnectionAsync(ct);
        if (await Read(connection, null, seller.Value!.Value.StoreId, id, ct) is null) return Results.NotFound();
        await using var command = connection.CreateCommand();
        command.CommandText = "select id,action,created_at from app.promotion_event where promotion_id=@id and store_id=@store order by created_at desc,id desc limit 100";
        command.Parameters.AddWithValue("id", id); command.Parameters.AddWithValue("store", seller.Value.Value.StoreId);
        var events = new List<object>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) events.Add(new { id = reader.GetGuid(0), action = reader.GetString(1), createdAt = reader.GetDateTime(2) });
        return Results.Ok(events);
    }

    private sealed record Evaluation(string? Token, List<ProductRow> Products, List<Conflict> Conflicts, IResult? Error);

    private static async Task<IResult> BuildPreview(NpgsqlConnection connection, NpgsqlTransaction? tx, SellerContext seller,
        PromotionWrite request, CancellationToken ct)
    {
        var result = await Evaluate(connection, tx, seller, request, ct);
        if (result.Error is not null) return result.Error;
        var items = result.Products.Select(p =>
        {
            var discounted = Price(p.Price, request.DiscountType, request.DiscountValue);
            return new { productId = p.Id, p.Title, p.Sku, p.Category, originalPrice = p.Price,
                discountedPrice = discounted, savings = p.Price - discounted,
                effectivePercent = Math.Round((p.Price - discounted) / p.Price * 100, 2), p.Version };
        }).ToArray();
        return Results.Ok(new { previewToken = result.Token, items, conflicts = result.Conflicts,
            request.StartDate, request.EndDate, request.DiscountType, request.DiscountValue,
            canConfirm = !request.Enabled || result.Conflicts.Count == 0, readOnly = true });
    }

    private static async Task<Evaluation> Evaluate(NpgsqlConnection connection, NpgsqlTransaction? tx, SellerContext seller,
        PromotionWrite request, CancellationToken ct)
    {
        // The indexed database query bounds the working set; hash sets keep selection and conflict intersections linear.
        await using var command = connection.CreateCommand(); command.Transaction = tx;
        command.CommandText = """
            select p.id,p.title,p.sku,p.price,p.stock_quantity,p.status,p.version,p.category_id,
                   coalesce(c.name,cc.name,'Uncategorized'),m.id
            from app.product_listing p
            left join ref.category c on c.id=p.category_id
            left join app.seller_custom_category cc on cc.id=p.custom_category_id
            left join app.product_media m on m.listing_id=p.id and m.is_primary
            where p.store_id=@store and p.seller_profile_id=@seller and p.status='published'
              and (p.id=any(@products) or p.category_id=any(@categories))
            order by p.id;
            """;
        command.Parameters.AddWithValue("store", seller.StoreId); command.Parameters.AddWithValue("seller", seller.SellerId);
        command.Parameters.AddWithValue("products", request.ProductIds); command.Parameters.AddWithValue("categories", request.CategoryIds);
        var products = new List<ProductRow>();
        await using (var reader = await command.ExecuteReaderAsync(ct))
            while (await reader.ReadAsync(ct)) products.Add(new ProductRow(reader.GetGuid(0), reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetString(2), reader.GetDecimal(3), reader.GetInt32(4),
                reader.GetString(5), reader.GetInt32(6), reader.IsDBNull(7) ? null : reader.GetGuid(7),
                reader.GetString(8), reader.IsDBNull(9) ? null : reader.GetGuid(9)));
        var ids = products.Select(p => p.Id).ToHashSet();
        if (products.Count == 0 || request.ProductIds.Any(id => !ids.Contains(id)))
            return new(null, products, [], Bad("Every selected product must be published and belong to this store."));
        if (request.DiscountType == "fixed" && products.Any(p => request.DiscountValue >= p.Price))
            return new(null, products, [], Bad("A fixed discount must be less than every selected base price."));
        await using (var category = connection.CreateCommand())
        {
            category.Transaction = tx;
            category.CommandText = """
                select count(distinct s.category_id) from app.seller_category_configuration c
                join app.seller_category_selection s on s.configuration_id=c.id
                join ref.category r on r.id=s.category_id and r.mode='trove' and r.is_active
                where c.store_id=@store and c.seller_profile_id=@seller and c.completed_at is not null
                  and s.category_id=any(@categories);
                """;
            category.Parameters.AddWithValue("store", seller.StoreId); category.Parameters.AddWithValue("seller", seller.SellerId);
            category.Parameters.AddWithValue("categories", request.CategoryIds);
            if ((long)(await category.ExecuteScalarAsync(ct) ?? 0L) != request.CategoryIds.Length)
                return new(null, products, [], Bad("A selected category is not enabled for this store."));
        }
        var conflicts = new Dictionary<Guid, (string Name, DateOnly Start, DateOnly End, HashSet<Guid> Ids)>();
        await using (var check = connection.CreateCommand())
        {
            check.Transaction = tx;
            check.CommandText = """
                select distinct promotion.id,promotion.name,promotion.start_date,promotion.end_date,listing.id
                from app.promotion promotion
                join app.promotion_scope scope on scope.promotion_id=promotion.id and scope.store_id=promotion.store_id
                join app.product_listing listing on listing.store_id=promotion.store_id
                    and listing.status='published'
                    and (scope.product_listing_id=listing.id or scope.category_id=listing.category_id)
                where promotion.store_id=@store and promotion.id<>@id and promotion.enabled
                  and promotion.start_date<=@end and promotion.end_date>=@start
                  and promotion.end_date >= (now() at time zone 'Asia/Karachi')::date
                  and listing.id=any(@ids);
                """;
            check.Parameters.AddWithValue("store", seller.StoreId); check.Parameters.AddWithValue("id", request.Id);
            check.Parameters.Add("start", NpgsqlDbType.Date).Value = request.StartDate;
            check.Parameters.Add("end", NpgsqlDbType.Date).Value = request.EndDate;
            check.Parameters.AddWithValue("ids", ids.ToArray());
            await using var reader = await check.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                var id = reader.GetGuid(0);
                if (!conflicts.TryGetValue(id, out var value)) value = (reader.GetString(1), reader.GetFieldValue<DateOnly>(2), reader.GetFieldValue<DateOnly>(3), []);
                value.Ids.Add(reader.GetGuid(4)); conflicts[id] = value;
            }
        }
        var ordered = conflicts.OrderBy(x => x.Key).Select(x => new Conflict(x.Key, x.Value.Name,
            x.Value.Ids.Order().ToArray(), x.Value.Start, x.Value.End)).ToList();
        var fingerprint = JsonSerializer.Serialize(new { seller.StoreId, request.Id, request.Version,
            name = request.Name.Trim(), request.DiscountType, request.DiscountValue, request.StartDate, request.EndDate,
            request.Enabled, productIds = request.ProductIds.Order(), categoryIds = request.CategoryIds.Order(),
            products = products.Select(p => new { p.Id, p.Price, p.Version, p.CategoryId }), conflicts = ordered });
        return new(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(fingerprint))), products, ordered, null);
    }

    private static decimal Price(decimal original, string type, decimal value) =>
        Math.Round(type == "percentage" ? original * (1 - value / 100) : original - value, 0, MidpointRounding.AwayFromZero);

    private static string? Validate(PromotionWrite request)
    {
        if (request.Id == Guid.Empty || request.Version < 1) return "A valid promotion ID and version are required.";
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 80) return "Enter a promotion name of at most 80 characters.";
        if (request.DiscountType is not ("percentage" or "fixed") || request.DiscountValue <= 0 || request.DiscountValue > 999999999999.99m ||
            (request.DiscountType == "percentage" && request.DiscountValue > 100)) return "Enter a supported positive discount.";
        if (request.StartDate == default || request.EndDate == default || request.EndDate < request.StartDate)
            return "Enter a valid start and end date.";
        if (request.EndDate < LocalToday()) return "A promotion cannot end in the past.";
        if (request.ProductIds is null || request.CategoryIds is null || request.ProductIds.Length + request.CategoryIds.Length is < 1 or > MaxSelection ||
            request.ProductIds.Contains(Guid.Empty) || request.CategoryIds.Contains(Guid.Empty) ||
            request.ProductIds.Distinct().Count() != request.ProductIds.Length || request.CategoryIds.Distinct().Count() != request.CategoryIds.Length)
            return "Choose 1 to 100 distinct products or categories.";
        return null;
    }

    private static DateOnly LocalToday() => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow,
        TimeZoneInfo.FindSystemTimeZoneById("Asia/Karachi")).DateTime);

    private static async Task LockStore(NpgsqlConnection connection, NpgsqlTransaction tx, Guid store, CancellationToken ct)
    {
        await using var command = connection.CreateCommand(); command.Transaction = tx;
        command.CommandText = "select pg_advisory_xact_lock(hashtextextended(@store::text, 0))";
        command.Parameters.AddWithValue("store", store);
        await command.ExecuteNonQueryAsync(ct);
    }

    private static async Task InsertScope(NpgsqlConnection connection, NpgsqlTransaction tx, Guid promotion, Guid store,
        Guid? product, Guid? category, CancellationToken ct)
    {
        await using var command = connection.CreateCommand(); command.Transaction = tx;
        command.CommandText = "insert into app.promotion_scope(promotion_id,store_id,product_listing_id,category_id) values(@promotion,@store,@product,@category)";
        command.Parameters.AddWithValue("promotion", promotion); command.Parameters.AddWithValue("store", store);
        command.Parameters.Add("product", NpgsqlDbType.Uuid).Value = (object?)product ?? DBNull.Value;
        command.Parameters.Add("category", NpgsqlDbType.Uuid).Value = (object?)category ?? DBNull.Value;
        await command.ExecuteNonQueryAsync(ct);
    }

    private static async Task Audit(NpgsqlConnection connection, NpgsqlTransaction tx, SellerContext seller,
        Guid id, string action, object? before, object after, CancellationToken ct)
    {
        await using var command = connection.CreateCommand(); command.Transaction = tx;
        command.CommandText = "insert into app.promotion_event(promotion_id,store_id,actor_user_id,action,before_state,after_state) values(@promotion,@store,@actor,@action,@before,@after)";
        command.Parameters.AddWithValue("promotion", id); command.Parameters.AddWithValue("store", seller.StoreId);
        command.Parameters.AddWithValue("actor", seller.UserId); command.Parameters.AddWithValue("action", action);
        command.Parameters.Add("before", NpgsqlDbType.Jsonb).Value = before is null ? DBNull.Value : JsonSerializer.Serialize(before);
        command.Parameters.Add("after", NpgsqlDbType.Jsonb).Value = JsonSerializer.Serialize(after);
        await command.ExecuteNonQueryAsync(ct);
    }

    private static async Task<PromotionRow?> Read(NpgsqlConnection connection, NpgsqlTransaction? tx, Guid store, Guid id, CancellationToken ct)
    {
        await using var command = connection.CreateCommand(); command.Transaction = tx;
        command.CommandText = """
            select p.id,p.store_id,p.name,p.discount_type,p.discount_value,p.start_date,p.end_date,p.enabled,p.version,p.created_at,p.updated_at,
                   array(select s.product_listing_id from app.promotion_scope s where s.promotion_id=p.id and s.product_listing_id is not null order by s.product_listing_id),
                   array(select s.category_id from app.promotion_scope s where s.promotion_id=p.id and s.category_id is not null order by s.category_id)
            from app.promotion p where p.id=@id and p.store_id=@store;
            """;
        command.Parameters.AddWithValue("id", id); command.Parameters.AddWithValue("store", store);
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? new PromotionRow(reader.GetGuid(0), reader.GetGuid(1), reader.GetString(2),
            reader.GetString(3), reader.GetDecimal(4), reader.GetFieldValue<DateOnly>(5), reader.GetFieldValue<DateOnly>(6),
            reader.GetBoolean(7), reader.GetInt32(8), reader.GetDateTime(9), reader.GetDateTime(10),
            reader.GetFieldValue<Guid[]>(11), reader.GetFieldValue<Guid[]>(12)) : null;
    }

    private static object Response(PromotionRow row)
    {
        var today = LocalToday();
        var status = !row.Enabled ? "disabled" : row.StartDate > today ? "scheduled" : row.EndDate < today ? "expired" : "active";
        return new { row.Id, row.StoreId, row.Name, row.DiscountType, row.DiscountValue, row.ProductIds, row.CategoryIds,
            row.StartDate, row.EndDate, row.Enabled, row.Version, row.CreatedAt, row.UpdatedAt, status };
    }

    private static IResult Bad(string error) => Results.BadRequest(new { error });
}
