using System.Security.Claims;
using Npgsql;

namespace Conflumix.Api;

public static class ReuseReviewEndpoints
{
    private sealed record ReviewBody(int Rating,string? Comment);
    public static IEndpointRouteBuilder MapReuseReviewEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/reuse/listings/{listingId:guid}/reviews",Public);
        app.MapGet("/api/reuse/orders/{orderId:guid}/review",Mine).RequireAuthorization();
        app.MapPost("/api/reuse/orders/{orderId:guid}/review",Submit)
            .RequireAuthorization().RequireRateLimiting("seller-review");
        app.MapGet("/api/seller/reuse/reviews",Seller)
            .RequireAuthorization().RequireRateLimiting("seller-review");
        return app;
    }
    private static async Task<IResult> Public(Guid listingId,ConflumixDatabase database,CancellationToken ct)
    {
        if(database.DataSource is null)return Results.StatusCode(503);
        await using var db=await database.DataSource.OpenObservedConnectionAsync(ct);
        await using(var exists=new NpgsqlCommand("""
            SELECT 1 FROM app.reuse_listing WHERE id=@id AND status IN ('active','reserved','sold')
            """,db))
        {exists.Parameters.AddWithValue("id",listingId);
            if(await exists.ExecuteScalarAsync(ct) is null)return Results.NotFound();}
        var distribution=new int[5];
        await using(var summary=new NpgsqlCommand("""
            SELECT r.rating,count(*) FROM app.review r
            JOIN app.reuse_transaction t ON t.id=r.reuse_transaction_id
            WHERE t.listing_id=@listing AND r.mode='reuse' AND r.status='published'
            GROUP BY r.rating
            """,db))
        {summary.Parameters.AddWithValue("listing",listingId);
            await using var rows=await summary.ExecuteReaderAsync(ct);
            while(await rows.ReadAsync(ct))distribution[rows.GetInt16(0)-1]=checked((int)rows.GetInt64(1));}
        var count=distribution.Sum();
        decimal? average=count==0?null:Math.Round(distribution.Select((n,i)=>(decimal)n*(i+1)).Sum()/count,2);
        var items=new List<object>();
        await using(var cmd=new NpgsqlCommand("""
            SELECT r.id,r.rating,r.comment,r.created_at,
              CASE WHEN us.public_profile_enabled
                THEN COALESCE(NULLIF(up.display_name,''),'Verified buyer')
                ELSE 'Verified buyer' END
            FROM app.review r JOIN app.reuse_transaction t ON t.id=r.reuse_transaction_id
            LEFT JOIN app.user_profile up ON up.user_id=r.author_user_id
            LEFT JOIN app.user_setting us ON us.user_id=r.author_user_id
            WHERE t.listing_id=@listing AND r.mode='reuse' AND r.status='published'
            ORDER BY r.created_at DESC,r.id DESC LIMIT 30
            """,db))
        {cmd.Parameters.AddWithValue("listing",listingId);
            await using var rows=await cmd.ExecuteReaderAsync(ct);
            while(await rows.ReadAsync(ct))items.Add(new{id=rows.GetGuid(0),rating=rows.GetInt16(1),
                comment=rows.IsDBNull(2)?null:rows.GetString(2),createdAt=rows.GetDateTime(3),
                displayName=rows.GetString(4),verifiedPurchase=true});}
        return Results.Ok(new{summary=new{count,average,distribution},items});
    }
    private static async Task<IResult> Mine(Guid orderId,ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase database,CancellationToken ct)
    {
        if(database.DataSource is null)return Results.StatusCode(503);
        var user=await profiles.EnsureAsync(principal,ct);
        if(user is not {Status:"active"})return Results.Unauthorized();
        await using var db=await database.DataSource.OpenObservedConnectionAsync(ct);
        await using var cmd=new NpgsqlCommand("""
            SELECT t.status,r.id,r.rating,r.comment,r.created_at FROM app.reuse_transaction t
            LEFT JOIN app.review r ON r.reuse_transaction_id=t.id AND r.mode='reuse'
            WHERE t.id=@order AND t.buyer_user_id=@buyer
            """,db);
        cmd.Parameters.AddWithValue("order",orderId);cmd.Parameters.AddWithValue("buyer",user.AccountId);
        await using var row=await cmd.ExecuteReaderAsync(ct);
        if(!await row.ReadAsync(ct))return Results.NotFound();
        return Results.Ok(new{eligible=row.GetString(0)=="completed"&&row.IsDBNull(1),
            review=row.IsDBNull(1)?null:(object)new{id=row.GetGuid(1),rating=row.GetInt16(2),
                comment=row.IsDBNull(3)?null:row.GetString(3),createdAt=row.GetDateTime(4)}});
    }
    private static async Task<IResult> Submit(Guid orderId,ReviewBody input,ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase database,CancellationToken ct)
    {
        if(input.Rating is <1 or >5||input.Comment?.Length>2000)
            return Results.BadRequest(new{error="Rating must be 1–5 and comment at most 2000 characters."});
        if(database.DataSource is null)return Results.StatusCode(503);
        var user=await profiles.EnsureAsync(principal,ct);
        if(user is not {Status:"active"})return Results.Unauthorized();
        await using var db=await database.DataSource.OpenObservedConnectionAsync(ct);
        await using var tx=await db.BeginTransactionAsync(ct);
        Guid? seller=null;
        await using(var cmd=new NpgsqlCommand("""
            SELECT seller_user_id FROM app.reuse_transaction
            WHERE id=@order AND buyer_user_id=@buyer AND status='completed'
            FOR UPDATE
            """,db,tx))
        {cmd.Parameters.AddWithValue("order",orderId);cmd.Parameters.AddWithValue("buyer",user.AccountId);
            seller=await cmd.ExecuteScalarAsync(ct) as Guid?;}
        if(seller is null)return Results.Conflict(new{error="Only a completed purchase can be reviewed."});
        Guid? reviewId;
        await using(var cmd=new NpgsqlCommand("""
            INSERT INTO app.review(author_user_id,subject_user_id,mode,reuse_transaction_id,
              rating,comment,status)
            VALUES(@buyer,@seller,'reuse',@order,@rating,@comment,'published')
            ON CONFLICT DO NOTHING RETURNING id
            """,db,tx))
        {cmd.Parameters.AddWithValue("buyer",user.AccountId);cmd.Parameters.AddWithValue("seller",seller.Value);
            cmd.Parameters.AddWithValue("order",orderId);cmd.Parameters.AddWithValue("rating",input.Rating);
            cmd.Parameters.AddWithValue("comment",(object?)input.Comment?.Trim()??DBNull.Value);
            reviewId=await cmd.ExecuteScalarAsync(ct) as Guid?;}
        if(reviewId is null)return Results.Conflict(new{error="This transaction was already reviewed."});
        await NotificationEndpoints.Add(db,tx,seller.Value,"reuse","reuse_review_published",
            "RELAY buyer review","A buyer reviewed a completed RELAY transaction.","review",reviewId.Value,
            "/dashboard/reuse/reviews",$"reuse-review:{reviewId}:seller",ct);
        await tx.CommitAsync(ct);
        return Results.Created($"/api/reuse/orders/{orderId}/review",new{id=reviewId,status="published"});
    }
    private static async Task<IResult> Seller(ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase database,CancellationToken ct)
    {
        if(database.DataSource is null)return Results.StatusCode(503);
        var user=await profiles.EnsureAsync(principal,ct);
        if(user is not {Status:"active"})return Results.Unauthorized();
        await using var db=await database.DataSource.OpenObservedConnectionAsync(ct);
        var items=new List<object>();
        await using var cmd=new NpgsqlCommand("""
            SELECT r.id,r.rating,r.comment,r.created_at,t.id,t.title_snapshot,
              CASE WHEN us.public_profile_enabled THEN
                COALESCE(NULLIF(up.display_name,''),'Verified buyer') ELSE 'Verified buyer' END
            FROM app.review r JOIN app.reuse_transaction t ON t.id=r.reuse_transaction_id
            LEFT JOIN app.user_profile up ON up.user_id=r.author_user_id
            LEFT JOIN app.user_setting us ON us.user_id=r.author_user_id
            WHERE r.mode='reuse' AND r.subject_user_id=@seller
            ORDER BY r.created_at DESC,r.id DESC LIMIT 100
            """,db);
        cmd.Parameters.AddWithValue("seller",user.AccountId);
        await using var rows=await cmd.ExecuteReaderAsync(ct);
        while(await rows.ReadAsync(ct))items.Add(new{id=rows.GetGuid(0),rating=rows.GetInt16(1),
            comment=rows.IsDBNull(2)?null:rows.GetString(2),createdAt=rows.GetDateTime(3),
            orderId=rows.GetGuid(4),title=rows.IsDBNull(5)?"RELAY item":rows.GetString(5),
            displayName=rows.GetString(6)});
        return Results.Ok(new{items});
    }
}
