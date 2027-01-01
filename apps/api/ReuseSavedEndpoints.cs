using System.Security.Claims;
using Npgsql;

namespace Conflumix.Api;

public static class ReuseSavedEndpoints
{
    public static void MapReuseSavedEndpoints(this IEndpointRouteBuilder app)
    {
        var group=app.MapGroup("/api/reuse/saved-listings").RequireAuthorization().RequireRateLimiting("seller");
        group.MapGet("",List);
        group.MapPut("/{id:guid}",Save);
        group.MapDelete("/{id:guid}",Remove);
    }
    private static async Task<(Guid? Id,IResult? Error)> Buyer(ClaimsPrincipal user,ProfileStore profiles,
        ConflumixDatabase db,CancellationToken ct)
    {
        if(db.DataSource is null)return(null,Results.StatusCode(503));
        var profile=await profiles.EnsureAsync(user,ct);
        return profile is {Status:"active"}?(profile.AccountId,null):(null,Results.Unauthorized());
    }
    private static async Task<IResult> List(ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var buyer=await Buyer(user,profiles,db,ct);if(buyer.Error is not null)return buyer.Error;
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var command=new NpgsqlCommand("""
            select l.id,si.saved_at,l.title,l.asking_price,l.status,l.availability,
              coalesce(c.name,cc.name,'Uncategorized'),m.id,l.owner_user_id is not null
            from app.saved_item si join app.reuse_listing l on l.id=si.reuse_listing_id
            left join ref.category c on c.id=l.category_id
            left join app.seller_custom_category cc on cc.id=l.custom_category_id
            left join lateral(select rm.id from app.reuse_media rm join app.uploaded_asset a on a.id=rm.asset_id
              and a.deleted_at is null and a.bucket='product-media' and a.mime_type like 'image/%' where rm.listing_id=l.id
              order by rm.is_primary desc,rm.sort_order,rm.id limit 1)m on true
            where si.user_id=@buyer order by si.saved_at desc,si.id desc limit 200
            """,connection);
        command.Parameters.AddWithValue("buyer",buyer.Id!.Value);var items=new List<object>();
        await using var reader=await command.ExecuteReaderAsync(ct);
        while(await reader.ReadAsync(ct)){var id=reader.GetGuid(0);items.Add(new{id,savedAt=reader.GetDateTime(1),title=reader.GetString(2),
            askingPrice=reader.GetDecimal(3),status=reader.GetString(4),availability=reader.GetString(5),category=reader.GetString(6),
            imageUrl=reader.IsDBNull(7)?null:$"/api/reuse/listings/{id}/images/{reader.GetGuid(7)}",
            sellerPathway=reader.GetBoolean(8)?"personal":"professional"});}
        return Results.Ok(new{items});
    }
    private static async Task<IResult> Save(Guid id,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var buyer=await Buyer(user,profiles,db,ct);if(buyer.Error is not null)return buyer.Error;
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var command=new NpgsqlCommand("""
            insert into app.saved_item(user_id,reuse_listing_id)
            select @buyer,l.id from app.reuse_listing l
            left join app.seller_participation p on p.seller_profile_id=l.seller_profile_id and p.mode='reuse' and p.status='active'
            left join app.store s on s.seller_profile_id=l.seller_profile_id and s.mode='reuse' and s.status='active'
            left join app.app_user personal on personal.id=l.owner_user_id and personal.status='active'
            where l.id=@id and l.status='active' and (personal.id is not null or (p.id is not null and s.id is not null))
            on conflict(user_id,reuse_listing_id) where reuse_listing_id is not null do nothing
            """,connection);
        command.Parameters.AddWithValue("buyer",buyer.Id!.Value);command.Parameters.AddWithValue("id",id);
        if(await command.ExecuteNonQueryAsync(ct)==1)return Results.NoContent();
        await using var exists=new NpgsqlCommand("select 1 from app.saved_item where user_id=@buyer and reuse_listing_id=@id",connection);
        exists.Parameters.AddWithValue("buyer",buyer.Id.Value);exists.Parameters.AddWithValue("id",id);
        return await exists.ExecuteScalarAsync(ct) is null?Results.NotFound():Results.NoContent();
    }
    private static async Task<IResult> Remove(Guid id,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var buyer=await Buyer(user,profiles,db,ct);if(buyer.Error is not null)return buyer.Error;
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var command=new NpgsqlCommand("delete from app.saved_item where user_id=@buyer and reuse_listing_id=@id",connection);
        command.Parameters.AddWithValue("buyer",buyer.Id!.Value);command.Parameters.AddWithValue("id",id);
        await command.ExecuteNonQueryAsync(ct);return Results.NoContent();
    }
}
