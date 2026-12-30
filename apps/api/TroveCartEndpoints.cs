using System.Security.Claims;
using Npgsql;

namespace Conflumix.Api;

public static class TroveCartEndpoints
{
    private sealed record AddItem(Guid ListingId, Guid? VariantId, int Quantity);
    private sealed record ChangeQuantity(int Quantity);

    public static IEndpointRouteBuilder MapTroveCartEndpoints(this IEndpointRouteBuilder app)
    {
        var cart = app.MapGroup("/api/trove/cart").RequireAuthorization().RequireRateLimiting("seller");
        cart.MapGet("", Read);
        cart.MapPost("/items", Add);
        cart.MapPatch("/items/{itemId:guid}", Update);
        cart.MapDelete("/items/{itemId:guid}", Remove);
        return app;
    }

    private static async Task<(Guid? BuyerId, IResult? Error)> Buyer(
        ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase db, CancellationToken ct)
    {
        if (db.DataSource is null) return (null, Results.StatusCode(503));
        var profile = await profiles.EnsureAsync(principal, ct);
        if (profile is null) return (null, Results.Unauthorized());
        if (profile.Status != "active") return (null, Results.Forbid());
        return (profile.AccountId, null);
    }

    private static async Task<IResult> Read(ClaimsPrincipal principal, ProfileStore profiles,
        ConflumixDatabase db, CancellationToken ct)
    {
        var buyer = await Buyer(principal, profiles, db, ct);
        if (buyer.Error is not null) return buyer.Error;
        await using var connection = await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var command = new NpgsqlCommand("""
            SELECT ci.id,ci.listing_id,ci.variant_id,ci.quantity,ci.unit_price_snapshot,
                   p.title,p.store_id,s.name,p.status,p.stock_quantity,p.price,
                   v.label,v.stock_quantity,v.price,
                   (s.status='active' AND COALESCE(sp.status='active',false)
                    AND p.status='published' AND
                    (buyer_seller.id IS NULL OR p.seller_profile_id<>buyer_seller.id)) AS eligible
            FROM app.cart c JOIN app.cart_item ci ON ci.cart_id=c.id
            JOIN app.product_listing p ON p.id=ci.listing_id
            JOIN app.store s ON s.id=p.store_id
            LEFT JOIN app.seller_participation sp ON sp.seller_profile_id=p.seller_profile_id AND sp.mode='trove'
            LEFT JOIN app.listing_variant v ON v.id=ci.variant_id AND v.listing_id=p.id
            LEFT JOIN app.seller_profile buyer_seller ON buyer_seller.user_id=c.buyer_user_id
            WHERE c.buyer_user_id=@buyer AND c.status='active'
            ORDER BY ci.added_at,ci.id
            """, connection);
        command.Parameters.AddWithValue("buyer", buyer.BuyerId!.Value);
        var items = new List<object>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var variantId = reader.IsDBNull(2) ? (Guid?)null : reader.GetGuid(2);
            var available = variantId is null ? reader.GetInt32(9) : reader.IsDBNull(12) ? 0 : reader.GetInt32(12);
            items.Add(new {
                id=reader.GetGuid(0), listingId=reader.GetGuid(1), variantId,
                quantity=reader.GetInt32(3), priceAtAdd=reader.GetDecimal(4),
                title=reader.GetString(5), storeId=reader.GetGuid(6), storeName=reader.GetString(7),
                status=reader.GetString(8), availableQuantity=available,
                basePrice=variantId is null ? reader.GetDecimal(10) : reader.IsDBNull(13) ? (decimal?)null : reader.GetDecimal(13),
                variantLabel=reader.IsDBNull(11)?null:reader.GetString(11),
                eligible=reader.GetBoolean(14) && available>=reader.GetInt32(3)
            });
        }
        return Results.Ok(new { items, currency="PKR", pricesRequireCheckoutQuote=true });
    }

    private static async Task<IResult> Add(AddItem request, ClaimsPrincipal principal,
        ProfileStore profiles, ConflumixDatabase db, CancellationToken ct)
    {
        if (request.ListingId == Guid.Empty || request.Quantity is < 1 or > 100)
            return Results.BadRequest(new { error="Quantity must be between 1 and 100." });
        var buyer = await Buyer(principal, profiles, db, ct);
        if (buyer.Error is not null) return buyer.Error;
        await using var connection = await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        await using var product = new NpgsqlCommand("""
            SELECT COALESCE(v.price,p.price),
                   CASE WHEN @variant IS NULL THEN p.stock_quantity ELSE v.stock_quantity END
            FROM app.product_listing p
            JOIN app.store s ON s.id=p.store_id AND s.mode='trove' AND s.status='active'
            JOIN app.seller_participation sp ON sp.seller_profile_id=p.seller_profile_id
                AND sp.mode='trove' AND sp.status='active'
            JOIN app.seller_profile seller ON seller.id=p.seller_profile_id
            LEFT JOIN app.listing_variant v ON v.id=@variant AND v.listing_id=p.id AND v.is_active
            WHERE p.id=@listing AND p.status='published' AND seller.user_id<>@buyer
              AND (@variant IS NULL OR v.id IS NOT NULL)
            """, connection, transaction);
        product.Parameters.AddWithValue("listing", request.ListingId);
        product.Parameters.AddWithValue("variant", (object?)request.VariantId ?? DBNull.Value);
        product.Parameters.AddWithValue("buyer", buyer.BuyerId!.Value);
        decimal price;
        int stock;
        await using (var reader = await product.ExecuteReaderAsync(ct))
        {
            if (!await reader.ReadAsync(ct)) return Results.Conflict(new { error="This product is unavailable." });
            price=reader.GetDecimal(0);
            stock=reader.GetInt32(1);
        }
        if (stock<request.Quantity) return Results.Conflict(new { error="Insufficient stock." });
        Guid cartId;
        await using (var cart = new NpgsqlCommand("""
            INSERT INTO app.cart (buyer_user_id) VALUES (@buyer)
            ON CONFLICT (buyer_user_id) WHERE status='active'
            DO UPDATE SET updated_at=now() RETURNING id
            """,connection,transaction))
        {
            cart.Parameters.AddWithValue("buyer",buyer.BuyerId.Value);
            cartId=(Guid)(await cart.ExecuteScalarAsync(ct))!;
        }
        await using (var item = new NpgsqlCommand("""
            SELECT id,quantity FROM app.cart_item
            WHERE cart_id=@cart AND listing_id=@listing
              AND variant_id IS NOT DISTINCT FROM @variant FOR UPDATE
            """,connection,transaction))
        {
            item.Parameters.AddWithValue("cart",cartId);
            item.Parameters.AddWithValue("listing",request.ListingId);
            item.Parameters.AddWithValue("variant",(object?)request.VariantId??DBNull.Value);
            await using var reader=await item.ExecuteReaderAsync(ct);
            if (await reader.ReadAsync(ct))
            {
                var itemId=reader.GetGuid(0);
                var newQuantity=reader.GetInt32(1)+request.Quantity;
                await reader.CloseAsync();
                if (newQuantity>stock || newQuantity>100)
                    return Results.Conflict(new { error="Quantity exceeds available stock or cart limit." });
                await using var update=new NpgsqlCommand("""
                    UPDATE app.cart_item SET quantity=@qty WHERE id=@id
                    """,connection,transaction);
                update.Parameters.AddWithValue("qty",newQuantity);
                update.Parameters.AddWithValue("id",itemId);
                await update.ExecuteNonQueryAsync(ct);
                await transaction.CommitAsync(ct);
                return Results.Ok(new { itemId,quantity=newQuantity });
            }
        }
        await using (var insert = new NpgsqlCommand("""
            INSERT INTO app.cart_item (cart_id,listing_id,variant_id,quantity,unit_price_snapshot)
            VALUES (@cart,@listing,@variant,@qty,@price) RETURNING id
            """,connection,transaction))
        {
            insert.Parameters.AddWithValue("cart",cartId);
            insert.Parameters.AddWithValue("listing",request.ListingId);
            insert.Parameters.AddWithValue("variant",(object?)request.VariantId??DBNull.Value);
            insert.Parameters.AddWithValue("qty",request.Quantity);
            insert.Parameters.AddWithValue("price",price);
            var itemId=(Guid)(await insert.ExecuteScalarAsync(ct))!;
            await transaction.CommitAsync(ct);
            return Results.Created($"/api/trove/cart/items/{itemId}",new { itemId,quantity=request.Quantity });
        }
    }

    private static async Task<IResult> Update(Guid itemId, ChangeQuantity request,
        ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase db, CancellationToken ct)
    {
        if (request.Quantity is < 1 or > 100) return Results.BadRequest();
        var buyer = await Buyer(principal, profiles, db, ct);
        if (buyer.Error is not null) return buyer.Error;
        await using var connection = await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var command = new NpgsqlCommand("""
            UPDATE app.cart_item ci SET quantity=@qty FROM app.cart c
            WHERE ci.id=@item AND ci.cart_id=c.id AND c.buyer_user_id=@buyer
              AND c.status='active' AND @qty <= COALESCE(
                (SELECT CASE WHEN ci.variant_id IS NULL THEN p.stock_quantity ELSE v.stock_quantity END
                 FROM app.product_listing p LEFT JOIN app.listing_variant v
                   ON v.listing_id=p.id AND v.id=ci.variant_id AND v.is_active
                 WHERE p.id=ci.listing_id AND p.status='published'),0)
            RETURNING ci.id
            """, connection);
        command.Parameters.AddWithValue("item", itemId);
        command.Parameters.AddWithValue("qty", request.Quantity);
        command.Parameters.AddWithValue("buyer", buyer.BuyerId!.Value);
        return await command.ExecuteScalarAsync(ct) is null
            ? Results.Conflict(new { error="Item unavailable or quantity exceeds stock." })
            : Results.Ok();
    }

    private static async Task<IResult> Remove(Guid itemId, ClaimsPrincipal principal,
        ProfileStore profiles, ConflumixDatabase db, CancellationToken ct)
    {
        var buyer = await Buyer(principal, profiles, db, ct);
        if (buyer.Error is not null) return buyer.Error;
        await using var connection = await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var command = new NpgsqlCommand("""
            DELETE FROM app.cart_item ci USING app.cart c
            WHERE ci.id=@item AND ci.cart_id=c.id AND c.buyer_user_id=@buyer AND c.status='active'
            """, connection);
        command.Parameters.AddWithValue("item", itemId);
        command.Parameters.AddWithValue("buyer", buyer.BuyerId!.Value);
        return await command.ExecuteNonQueryAsync(ct)>0 ? Results.NoContent() : Results.NotFound();
    }
}
