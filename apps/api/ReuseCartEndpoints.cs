using System.Security.Claims;
using Npgsql;

namespace Conflumix.Api;

// RELAY lines share the authenticated app.cart identity with TROVE, while
// checkout remains marketplace-specific and revalidates every line.
public static class ReuseCartEndpoints
{
    private sealed record AddItem(Guid ListingId, int Quantity);

    public static IEndpointRouteBuilder MapReuseCartEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/reuse/cart").RequireAuthorization().RequireRateLimiting("seller");
        group.MapGet("", Read);
        group.MapPost("/items", Add);
        group.MapDelete("/items/{itemId:guid}", Remove);
        return app;
    }

    private static async Task<(Guid? Id, IResult? Error)> Buyer(ClaimsPrincipal principal,
        ProfileStore profiles, ConflumixDatabase database, CancellationToken ct)
    {
        if (database.DataSource is null) return (null, Results.StatusCode(503));
        var profile = await profiles.EnsureAsync(principal, ct);
        return profile is { Status: "active" } ? (profile.AccountId, null) : (null, Results.Unauthorized());
    }

    private static async Task<IResult> Read(ClaimsPrincipal principal, ProfileStore profiles,
        ConflumixDatabase database, CancellationToken ct)
    {
        var buyer = await Buyer(principal, profiles, database, ct);
        if (buyer.Error is not null) return buyer.Error;
        await using var db = await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            SELECT ci.id,l.id,ci.quantity,ci.unit_price_snapshot,l.asking_price,l.title,
              l.condition,l.status,l.availability,l.quantity,s.id,s.name,
              (l.status='active' AND l.availability='available' AND l.quantity>=ci.quantity
                AND s.status='active' AND p.status='active' AND seller.user_id<>@buyer) AS eligible
            FROM app.cart c JOIN app.cart_item ci ON ci.cart_id=c.id
            JOIN app.reuse_listing l ON l.id=ci.reuse_listing_id
            JOIN app.seller_profile seller ON seller.id=l.seller_profile_id
            JOIN app.seller_participation p ON p.seller_profile_id=seller.id AND p.mode='reuse'
            JOIN app.store s ON s.seller_profile_id=seller.id AND s.mode='reuse'
            WHERE c.buyer_user_id=@buyer AND c.status='active'
            ORDER BY ci.added_at,ci.id
            """, db);
        cmd.Parameters.AddWithValue("buyer", buyer.Id!.Value);
        var items = new List<object>();
        await using var rows = await cmd.ExecuteReaderAsync(ct);
        while (await rows.ReadAsync(ct)) items.Add(new {
            id=rows.GetGuid(0), listingId=rows.GetGuid(1), quantity=rows.GetInt32(2),
            priceAtAdd=rows.GetDecimal(3), currentPrice=rows.GetDecimal(4), title=rows.GetString(5),
            condition=rows.GetString(6), status=rows.GetString(7), availability=rows.GetString(8),
            availableQuantity=rows.GetInt32(9), storeId=rows.GetGuid(10), storeName=rows.GetString(11),
            eligible=rows.GetBoolean(12), priceChanged=rows.GetDecimal(3)!=rows.GetDecimal(4)
        });
        return Results.Ok(new { items, currency="PKR", pricesRequireCheckoutQuote=true });
    }

    private static async Task<IResult> Add(AddItem request, ClaimsPrincipal principal,
        ProfileStore profiles, ConflumixDatabase database, CancellationToken ct)
    {
        if (request.ListingId==Guid.Empty || request.Quantity is < 1 or > 100)
            return Results.BadRequest(new { error="Choose a valid quantity." });
        var buyer = await Buyer(principal, profiles, database, ct);
        if (buyer.Error is not null) return buyer.Error;
        await using var db = await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx = await db.BeginTransactionAsync(ct);
        decimal price; int available;
        await using (var cmd = new NpgsqlCommand("""
            SELECT l.asking_price,l.quantity FROM app.reuse_listing l
            JOIN app.seller_profile seller ON seller.id=l.seller_profile_id
            JOIN app.seller_participation p ON p.seller_profile_id=seller.id
              AND p.mode='reuse' AND p.status='active'
            JOIN app.store s ON s.seller_profile_id=seller.id
              AND s.mode='reuse' AND s.status='active'
            WHERE l.id=@listing AND l.status='active' AND l.availability='available'
              AND l.asking_price>0 AND seller.user_id<>@buyer
            FOR UPDATE OF l
            """, db, tx))
        {
            cmd.Parameters.AddWithValue("listing",request.ListingId);
            cmd.Parameters.AddWithValue("buyer",buyer.Id!.Value);
            await using var row = await cmd.ExecuteReaderAsync(ct);
            if (!await row.ReadAsync(ct)) return Results.Conflict(new { error="This RELAY item is unavailable." });
            price=row.GetDecimal(0); available=row.GetInt32(1);
        }
        if (available<request.Quantity) return Results.Conflict(new { error="The requested quantity is unavailable." });
        Guid cartId;
        await using (var cart = new NpgsqlCommand("""
            INSERT INTO app.cart(buyer_user_id) VALUES(@buyer)
            ON CONFLICT(buyer_user_id) WHERE status='active'
            DO UPDATE SET updated_at=now() RETURNING id
            """,db,tx))
        { cart.Parameters.AddWithValue("buyer",buyer.Id.Value); cartId=(Guid)(await cart.ExecuteScalarAsync(ct))!; }
        await using (var add = new NpgsqlCommand("""
            INSERT INTO app.cart_item(cart_id,reuse_listing_id,quantity,unit_price_snapshot)
            VALUES(@cart,@listing,@qty,@price)
            ON CONFLICT(cart_id,reuse_listing_id) WHERE reuse_listing_id IS NOT NULL DO NOTHING
            RETURNING id
            """,db,tx))
        {
            add.Parameters.AddWithValue("cart",cartId); add.Parameters.AddWithValue("listing",request.ListingId);
            add.Parameters.AddWithValue("qty",request.Quantity); add.Parameters.AddWithValue("price",price);
            if (await add.ExecuteScalarAsync(ct) is not Guid itemId)
                return Results.Conflict(new { error="This item is already in your cart." });
            await ReuseEngagementEndpoints.RecordAsync(db,tx,request.ListingId,buyer.Id.Value,"cart_add",ct);
            await tx.CommitAsync(ct);
            return Results.Created($"/api/reuse/cart/items/{itemId}",new { itemId,quantity=request.Quantity });
        }
    }

    private static async Task<IResult> Remove(Guid itemId, ClaimsPrincipal principal,
        ProfileStore profiles, ConflumixDatabase database, CancellationToken ct)
    {
        var buyer = await Buyer(principal, profiles, database, ct);
        if (buyer.Error is not null) return buyer.Error;
        await using var db = await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            DELETE FROM app.cart_item ci USING app.cart c
            WHERE ci.id=@item AND ci.cart_id=c.id AND ci.reuse_listing_id IS NOT NULL
              AND c.buyer_user_id=@buyer AND c.status='active'
            """,db);
        cmd.Parameters.AddWithValue("item",itemId); cmd.Parameters.AddWithValue("buyer",buyer.Id!.Value);
        return await cmd.ExecuteNonQueryAsync(ct)==1 ? Results.NoContent() : Results.NotFound();
    }
}
