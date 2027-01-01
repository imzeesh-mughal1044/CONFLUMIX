using System.Security.Claims;
using Npgsql;

namespace Conflumix.Api;

public static class TroveReviewEndpoints
{
    private sealed record SubmitReview(int Rating,string? Comment);

    public static IEndpointRouteBuilder MapTroveReviewEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/trove/products/{productId:guid}/reviews",PublicReviews);
        var buyer=app.MapGroup("/api/trove/reviews").RequireAuthorization().RequireRateLimiting("seller-review");
        buyer.MapGet("/mine",Mine);
        buyer.MapGet("/opportunities",Opportunities);
        app.MapPost("/api/trove/orders/{orderId:guid}/items/{itemId:guid}/review",Submit)
            .RequireAuthorization().RequireRateLimiting("seller-review");
        app.MapGet("/api/seller/trove/reviews",SellerReviews)
            .RequireAuthorization().RequireRateLimiting("seller-review");
        return app;
    }

    private static async Task<(Guid? User,IResult? Error)> Resolve(ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        if(db.DataSource is null)return(null,Results.StatusCode(503));
        var profile=await profiles.EnsureAsync(principal,ct);
        return profile is {Status:"active"}?(profile.AccountId,null):(null,Results.Unauthorized());
    }

    private static async Task<IResult> PublicReviews(Guid productId,HttpRequest request,
        ConflumixDatabase db,CancellationToken ct)
    {
        if(db.DataSource is null)return Results.StatusCode(503);
        var page=int.TryParse(request.Query["page"],out var p)?p:1;
        var size=int.TryParse(request.Query["pageSize"],out var s)?s:10;
        var rating=int.TryParse(request.Query["rating"],out var r)?r:0;
        var sort=request.Query["sort"].ToString();
        if(page is <1 or >10000||size is <1 or >30||rating is <0 or >5||
            sort is not ("" or "recent" or "highest" or "lowest"))
            return Results.BadRequest(new{error="Invalid review filters."});
        await using var connection=await db.DataSource.OpenObservedConnectionAsync(ct);
        await using(var exists=new NpgsqlCommand("""
            SELECT 1 FROM app.product_listing p
            JOIN app.store s ON s.id=p.store_id AND s.status='active' AND s.mode='trove'
            JOIN app.seller_participation sp ON sp.seller_profile_id=p.seller_profile_id
              AND sp.mode='trove' AND sp.status='active'
            WHERE p.id=@id AND p.status IN ('published','sold_out')
            """,connection))
        {
            exists.Parameters.AddWithValue("id",productId);
            if(await exists.ExecuteScalarAsync(ct) is null)return Results.NotFound();
        }
        var distribution=new int[5];
        await using(var summary=new NpgsqlCommand("""
            SELECT rating,count(*) FROM app.review
            WHERE mode='trove' AND status='published' AND product_listing_id=@product
            GROUP BY rating
            """,connection))
        {
            summary.Parameters.AddWithValue("product",productId);
            await using var reader=await summary.ExecuteReaderAsync(ct);
            while(await reader.ReadAsync(ct))distribution[reader.GetInt16(0)-1]=checked((int)reader.GetInt64(1));
        }
        var count=distribution.Sum();
        var average=count==0?(decimal?)null:Math.Round(
            distribution.Select((frequency,index)=>(decimal)(frequency*(index+1))).Sum()/count,2,
            MidpointRounding.AwayFromZero);
        var ordering=sort switch {"highest"=>"r.rating DESC,r.created_at DESC,r.id DESC",
            "lowest"=>"r.rating ASC,r.created_at DESC,r.id DESC",
            _=>"r.created_at DESC,r.id DESC"};
        await using var command=new NpgsqlCommand($"""
            SELECT r.id,r.rating,r.comment,r.created_at,
                   CASE WHEN us.public_profile_enabled THEN COALESCE(NULLIF(up.display_name,''),'Verified buyer')
                        ELSE 'Verified buyer' END
            FROM app.review r LEFT JOIN app.user_profile up ON up.user_id=r.author_user_id
            LEFT JOIN app.user_setting us ON us.user_id=r.author_user_id
            WHERE r.mode='trove' AND r.status='published' AND r.product_listing_id=@product
              AND (@rating=0 OR r.rating=@rating)
            ORDER BY {ordering} LIMIT @size OFFSET @offset
            """,connection);
        command.Parameters.AddWithValue("product",productId);
        command.Parameters.AddWithValue("rating",rating);
        command.Parameters.AddWithValue("size",size);
        command.Parameters.AddWithValue("offset",(page-1)*size);
        var items=new List<object>();
        await using(var reader=await command.ExecuteReaderAsync(ct))
            while(await reader.ReadAsync(ct))items.Add(new{id=reader.GetGuid(0),rating=reader.GetInt16(1),
                comment=reader.IsDBNull(2)?null:reader.GetString(2),createdAt=reader.GetDateTime(3),
                displayName=reader.GetString(4),verifiedPurchase=true});
        var filteredTotal=rating==0?count:distribution[rating-1];
        return Results.Ok(new{summary=new{count,average,distribution},items,page,pageSize=size,
            total=filteredTotal,hasMore=(long)page*size<filteredTotal});
    }

    private static async Task<IResult> Opportunities(ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase db,IConfiguration configuration,CancellationToken ct)
    {
        var resolved=await Resolve(principal,profiles,db,ct);
        if(resolved.Error is not null)return resolved.Error;
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var command=new NpgsqlCommand("""
            SELECT i.id,o.id,o.reference,i.title_snapshot,i.listing_id,
                   CASE WHEN r.id IS NOT NULL THEN 'reviewed'
                        WHEN o.status<>'completed' OR s.status<>'delivered' THEN 'awaiting_delivery'
                        WHEN NOT (o.payment_method='cod' AND o.payment_state IN ('not_collected','offline_recorded')
                              OR o.payment_method='safepay_sandbox' AND o.payment_state='sandbox_confirmed')
                          THEN 'payment_unverified'
                        WHEN i.listing_id IS NULL THEN 'listing_unavailable'
                        ELSE 'eligible' END AS eligibility,
                   r.rating,r.status,i.quantity,s.delivered_at
            FROM app.sales_order_item i JOIN app.sales_order o ON o.id=i.order_id
            LEFT JOIN app.shipment s ON s.order_id=o.id
            LEFT JOIN app.review r ON r.order_item_id=i.id AND r.mode='trove'
            WHERE o.buyer_user_id=@buyer ORDER BY o.placed_at DESC,i.id DESC LIMIT 100
            """,connection);
        command.Parameters.AddWithValue("buyer",resolved.User!.Value);
        var items=new List<object>();
        await using var reader=await command.ExecuteReaderAsync(ct);
        while(await reader.ReadAsync(ct))items.Add(new{itemId=reader.GetGuid(0),orderId=reader.GetGuid(1),
            orderReference=reader.GetString(2),title=reader.GetString(3),
            productId=reader.IsDBNull(4)?(Guid?)null:reader.GetGuid(4),eligibility=reader.GetString(5),
            rating=reader.IsDBNull(6)?(short?)null:reader.GetInt16(6),
            reviewStatus=reader.IsDBNull(7)?null:reader.GetString(7),quantity=reader.GetInt32(8),
            returnDeadlineUtc=reader.IsDBNull(9)?(DateTimeOffset?)null:TroveReturnPolicy.Deadline(reader.GetDateTime(9),configuration),
            returnRequestWindowOpen=!reader.IsDBNull(9)&&DateTimeOffset.UtcNow<=TroveReturnPolicy.Deadline(reader.GetDateTime(9),configuration)});
        return Results.Ok(new{items});
    }

    private static async Task<IResult> Mine(ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase db,CancellationToken ct)
    {
        var resolved=await Resolve(principal,profiles,db,ct);
        if(resolved.Error is not null)return resolved.Error;
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var command=new NpgsqlCommand("""
            SELECT r.id,r.sales_order_id,r.order_item_id,r.product_listing_id,
                   i.title_snapshot,r.rating,r.comment,r.status,r.created_at
            FROM app.review r JOIN app.sales_order_item i ON i.id=r.order_item_id
            WHERE r.mode='trove' AND r.author_user_id=@buyer
            ORDER BY r.created_at DESC,r.id DESC LIMIT 100
            """,connection);
        command.Parameters.AddWithValue("buyer",resolved.User!.Value);
        var items=new List<object>();
        await using var reader=await command.ExecuteReaderAsync(ct);
        while(await reader.ReadAsync(ct))items.Add(new{id=reader.GetGuid(0),orderId=reader.GetGuid(1),
            itemId=reader.GetGuid(2),productId=reader.IsDBNull(3)?(Guid?)null:reader.GetGuid(3),
            title=reader.GetString(4),rating=reader.GetInt16(5),
            comment=reader.IsDBNull(6)?null:reader.GetString(6),status=reader.GetString(7),
            createdAt=reader.GetDateTime(8)});
        return Results.Ok(new{items});
    }

    private static async Task<IResult> Submit(Guid orderId,Guid itemId,SubmitReview input,
        ClaimsPrincipal principal,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var resolved=await Resolve(principal,profiles,db,ct);
        if(resolved.Error is not null)return resolved.Error;
        var comment=input.Comment?.Trim();
        if(input.Rating is <1 or >5||comment?.Length>2000)
            return Results.BadRequest(new{error="Use a rating from 1 to 5 and at most 2000 characters."});
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx=await connection.BeginTransactionAsync(ct);
        Guid? sellerId=null,productId=null,reviewId=null;
        await using(var command=new NpgsqlCommand("""
            SELECT sp.user_id,i.listing_id FROM app.sales_order o
            JOIN app.sales_order_item i ON i.order_id=o.id AND i.id=@item
            JOIN app.seller_profile sp ON sp.id=o.seller_profile_id
            JOIN app.shipment s ON s.order_id=o.id AND s.status='delivered'
            WHERE o.id=@order AND o.buyer_user_id=@buyer AND o.status='completed'
              AND i.listing_id IS NOT NULL AND sp.user_id<>@buyer
              AND ((o.payment_method='cod' AND o.payment_state IN ('not_collected','offline_recorded'))
                OR (o.payment_method='safepay_sandbox' AND o.payment_state='sandbox_confirmed'))
            FOR UPDATE OF o
            """,connection,tx))
        {
            command.Parameters.AddWithValue("item",itemId);
            command.Parameters.AddWithValue("order",orderId);
            command.Parameters.AddWithValue("buyer",resolved.User!.Value);
            await using var reader=await command.ExecuteReaderAsync(ct);
            if(await reader.ReadAsync(ct)){sellerId=reader.GetGuid(0);productId=reader.GetGuid(1);}
        }
        if(sellerId is null){await tx.RollbackAsync(ct);return Results.Conflict(new{error="This purchased item is not eligible for review."});}
        await using(var command=new NpgsqlCommand("""
            INSERT INTO app.review(author_user_id,subject_user_id,mode,sales_order_id,
              order_item_id,product_listing_id,rating,comment,status)
            VALUES(@buyer,@seller,'trove',@order,@item,@product,@rating,@comment,'published')
            ON CONFLICT(order_item_id) WHERE mode='trove' DO NOTHING RETURNING id
            """,connection,tx))
        {
            command.Parameters.AddWithValue("buyer",resolved.User!.Value);
            command.Parameters.AddWithValue("seller",sellerId.Value);
            command.Parameters.AddWithValue("order",orderId);
            command.Parameters.AddWithValue("item",itemId);
            command.Parameters.AddWithValue("product",productId!.Value);
            command.Parameters.AddWithValue("rating",input.Rating);
            command.Parameters.Add("comment",NpgsqlTypes.NpgsqlDbType.Text).Value=(object?)comment??DBNull.Value;
            reviewId=await command.ExecuteScalarAsync(ct) as Guid?;
        }
        if(reviewId is null){await tx.RollbackAsync(ct);return Results.Conflict(new{error="This purchased item has already been reviewed."});}
        await NotificationEndpoints.Add(connection,tx,sellerId.Value,"trove","trove_review_received",
            "A buyer reviewed your product","A verified purchase review is ready to view.",
            "review",reviewId.Value,"/dashboard/new-products/reviews",$"trove-review:{reviewId}",ct);
        await tx.CommitAsync(ct);
        return Results.Created($"/api/trove/reviews/mine",new{id=reviewId,status="published"});
    }

    private static async Task<IResult> SellerReviews(HttpRequest request,ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var seller=await TroveProductEndpoints.ResolveSeller(principal,profiles,db,ct);
        if(seller.Error is not null)return seller.Error;
        var page=int.TryParse(request.Query["page"],out var p)?p:1;
        var rating=int.TryParse(request.Query["rating"],out var r)?r:0;
        var product=Guid.TryParse(request.Query["productId"],out var id)?id:Guid.Empty;
        if(page is <1 or >10000||rating is <0 or >5 ||
            (request.Query.ContainsKey("productId")&&product==Guid.Empty))
            return Results.BadRequest(new{error="Invalid feedback filters."});
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var command=new NpgsqlCommand("""
            SELECT r.id,r.product_listing_id,i.title_snapshot,r.rating,r.comment,r.status,
                   r.created_at,CASE WHEN us.public_profile_enabled THEN COALESCE(NULLIF(up.display_name,''),'Verified buyer')
                     ELSE 'Verified buyer' END,count(*) OVER()
            FROM app.review r JOIN app.sales_order o ON o.id=r.sales_order_id
            JOIN app.sales_order_item i ON i.id=r.order_item_id
            LEFT JOIN app.user_profile up ON up.user_id=r.author_user_id
            LEFT JOIN app.user_setting us ON us.user_id=r.author_user_id
            WHERE r.mode='trove' AND o.store_id=@store AND (@rating=0 OR r.rating=@rating)
              AND (@product='00000000-0000-0000-0000-000000000000'::uuid OR r.product_listing_id=@product)
            ORDER BY r.created_at DESC,r.id DESC LIMIT 25 OFFSET @offset
            """,connection);
        command.Parameters.AddWithValue("store",seller.Value!.Value.StoreId);
        command.Parameters.AddWithValue("rating",rating);
        command.Parameters.AddWithValue("product",product);
        command.Parameters.AddWithValue("offset",(page-1)*25);
        var items=new List<object>();long total=0;
        await using var reader=await command.ExecuteReaderAsync(ct);
        while(await reader.ReadAsync(ct)){total=reader.GetInt64(8);items.Add(new{id=reader.GetGuid(0),
            productId=reader.IsDBNull(1)?(Guid?)null:reader.GetGuid(1),title=reader.GetString(2),
            rating=reader.GetInt16(3),comment=reader.IsDBNull(4)?null:reader.GetString(4),
            status=reader.GetString(5),createdAt=reader.GetDateTime(6),displayName=reader.GetString(7)});}
        return Results.Ok(new{items,page,pageSize=25,total,hasMore=(long)page*25<total});
    }
}
