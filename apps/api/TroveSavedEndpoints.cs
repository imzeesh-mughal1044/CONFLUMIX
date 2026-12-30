using System.Security.Claims;
using Npgsql;

namespace Conflumix.Api;

public static class TroveSavedEndpoints
{
    public static IEndpointRouteBuilder MapTroveSavedEndpoints(this IEndpointRouteBuilder app)
    {
        var buyer=app.MapGroup("/api/trove/saved-products").RequireAuthorization().RequireRateLimiting("seller");
        buyer.MapGet("",List);
        buyer.MapPut("/{id:guid}",Save);
        buyer.MapDelete("/{id:guid}",Remove);
        app.MapPost("/api/seller/trove/engagement/refresh",RefreshSellerEngagement)
            .RequireAuthorization().RequireRateLimiting("seller");
        return app;
    }
    private static async Task<(Guid? Id,IResult? Error)> Buyer(ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        if(db.DataSource is null)return(null,Results.StatusCode(503));
        var profile=await profiles.EnsureAsync(principal,ct);
        return profile is {Status:"active"}?(profile.AccountId,null):(null,Results.Unauthorized());
    }
    private static async Task<IResult> List(ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase db,CancellationToken ct)
    {
        var buyer=await Buyer(principal,profiles,db,ct);
        if(buyer.Error is not null)return buyer.Error;
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var command=new NpgsqlCommand("""
            SELECT si.product_listing_id,si.saved_at,p.title,p.price,
              CASE WHEN p.status='sold_out' THEN 0 ELSE coalesce((SELECT sum(v.stock_quantity)::integer FROM app.listing_variant v
                WHERE v.listing_id=p.id AND v.is_active HAVING count(*)>0),p.stock_quantity) END,p.status
            FROM app.saved_item si JOIN app.product_listing p ON p.id=si.product_listing_id
            WHERE si.user_id=@buyer AND si.product_listing_id IS NOT NULL
            ORDER BY si.saved_at DESC,si.id DESC LIMIT 200
            """,connection);
        command.Parameters.AddWithValue("buyer",buyer.Id!.Value);
        var items=new List<object>();
        await using var reader=await command.ExecuteReaderAsync(ct);
        while(await reader.ReadAsync(ct))items.Add(new{id=reader.GetGuid(0),savedAt=reader.GetDateTime(1),
            title=reader.GetString(2),price=reader.IsDBNull(3)?(decimal?)null:reader.GetDecimal(3),
            stock=reader.IsDBNull(4)?0:reader.GetInt32(4),status=reader.GetString(5)});
        return Results.Ok(new{items});
    }
    private static async Task<IResult> Save(Guid id,ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase db,CancellationToken ct)
    {
        var buyer=await Buyer(principal,profiles,db,ct);
        if(buyer.Error is not null)return buyer.Error;
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var command=new NpgsqlCommand("""
            INSERT INTO app.saved_item(user_id,product_listing_id)
            SELECT @buyer,p.id FROM app.product_listing p JOIN app.store s ON s.id=p.store_id
            WHERE p.id=@id AND p.status IN ('published','sold_out') AND s.status='active'
            ON CONFLICT (user_id,product_listing_id) WHERE product_listing_id IS NOT NULL DO NOTHING
            """,connection);
        command.Parameters.AddWithValue("buyer",buyer.Id!.Value);
        command.Parameters.AddWithValue("id",id);
        var inserted=await command.ExecuteNonQueryAsync(ct);
        if(inserted==1)return Results.NoContent();
        await using var exists=new NpgsqlCommand("SELECT 1 FROM app.saved_item WHERE user_id=@buyer AND product_listing_id=@id",connection);
        exists.Parameters.AddWithValue("buyer",buyer.Id.Value);
        exists.Parameters.AddWithValue("id",id);
        return await exists.ExecuteScalarAsync(ct) is null?Results.NotFound():Results.NoContent();
    }
    private static async Task<IResult> Remove(Guid id,ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase db,CancellationToken ct)
    {
        var buyer=await Buyer(principal,profiles,db,ct);
        if(buyer.Error is not null)return buyer.Error;
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var command=new NpgsqlCommand("DELETE FROM app.saved_item WHERE user_id=@buyer AND product_listing_id=@id",connection);
        command.Parameters.AddWithValue("buyer",buyer.Id!.Value);
        command.Parameters.AddWithValue("id",id);
        await command.ExecuteNonQueryAsync(ct);
        return Results.NoContent();
    }
    private static async Task<IResult> RefreshSellerEngagement(ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var seller=await TroveProductEndpoints.ResolveSeller(principal,profiles,db,ct);
        if(seller.Error is not null)return seller.Error;
        var day=DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow,
            TimeZoneInfo.FindSystemTimeZoneById("Asia/Karachi")));
        var start=TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(TimeOnly.MinValue),
            TimeZoneInfo.FindSystemTimeZoneById("Asia/Karachi"));
        var end=start.AddDays(1);
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx=await connection.BeginTransactionAsync(ct);
        await using var command=new NpgsqlCommand("""
            SELECT p.id,p.title,coalesce(cart.people,0),coalesce(saves.people,0)
            FROM app.product_listing p
            LEFT JOIN LATERAL (
              SELECT count(DISTINCT c.buyer_user_id)::integer AS people
              FROM app.cart_item ci JOIN app.cart c ON c.id=ci.cart_id
              WHERE ci.listing_id=p.id AND ci.added_at>=@start AND ci.added_at<@end
            ) cart ON true
            LEFT JOIN LATERAL (
              SELECT count(DISTINCT si.user_id)::integer AS people FROM app.saved_item si
              WHERE si.product_listing_id=p.id AND si.saved_at>=@start AND si.saved_at<@end
            ) saves ON true
            WHERE p.store_id=@store AND p.status IN ('published','sold_out')
              AND (coalesce(cart.people,0)>0 OR coalesce(saves.people,0)>0)
            ORDER BY p.id LIMIT 100
            """,connection,tx);
        command.Parameters.AddWithValue("store",seller.Value!.Value.StoreId);
        command.Parameters.AddWithValue("start",start);
        command.Parameters.AddWithValue("end",end);
        var summaries=new List<(Guid Id,string Title,int Cart,int Saves)>();
        await using(var reader=await command.ExecuteReaderAsync(ct))
            while(await reader.ReadAsync(ct))summaries.Add((reader.GetGuid(0),reader.GetString(1),
                reader.GetInt32(2),reader.GetInt32(3)));
        foreach(var row in summaries)
        {
            await using var insert=new NpgsqlCommand("""
                INSERT INTO app.notification(recipient_user_id,type_code,title,body,entity_type,
                  entity_id,deep_link,mode,dedupe_key)
                VALUES (@seller,'trove_engagement','TROVE product interest',@body,
                  'product_listing',@listing,'/dashboard/new-products/products','trove',@dedupe)
                ON CONFLICT (recipient_user_id,dedupe_key) WHERE dedupe_key IS NOT NULL
                DO UPDATE SET body=EXCLUDED.body,read_at=NULL
                WHERE app.notification.body IS DISTINCT FROM EXCLUDED.body
                """,connection,tx);
            insert.Parameters.AddWithValue("seller",seller.Value.Value.UserId);
            insert.Parameters.AddWithValue("body",$"{row.Title}: {row.Saves} distinct saves and {row.Cart} distinct cart additions today. These are interest, not sales.");
            insert.Parameters.AddWithValue("listing",row.Id);
            insert.Parameters.AddWithValue("dedupe",$"engagement:{row.Id}:{day:yyyy-MM-dd}");
            await insert.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);
        return Results.Ok(new{products=summaries.Count,day});
    }
}
