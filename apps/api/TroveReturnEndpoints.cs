using System.Security.Claims;
using System.Text.Json;
using Npgsql;

namespace Conflumix.Api;

public static class TroveReturnEndpoints
{
    private sealed record RequestReturn(string? ReasonCode,string? Explanation,int Quantity);
    private sealed record DecideReturn(string? Decision,string? Reason,string? Instructions);
    private sealed record TrackReturn(string? CourierName,string? TrackingReference);
    private sealed record ReceiveReturn(string? Disposition,string? Note);
    public static IEndpointRouteBuilder MapTroveReturnEndpoints(this IEndpointRouteBuilder app)
    {
        var buyer=app.MapGroup("/api/trove/returns").RequireAuthorization().RequireRateLimiting("seller-review");
        buyer.MapGet("/mine",Mine);
        buyer.MapPost("/orders/{orderId:guid}/items/{itemId:guid}",Request);
        buyer.MapPost("/{requestId:guid}/tracking",Track);
        var seller=app.MapGroup("/api/seller/trove/returns").RequireAuthorization().RequireRateLimiting("seller-review");
        seller.MapGet("",SellerList);
        seller.MapPost("/{requestId:guid}/decision",Decide);
        seller.MapPost("/{requestId:guid}/receive",Receive);
        seller.MapPost("/{requestId:guid}/complete",Complete);
        return app;
    }
    private static async Task<IResult> Request(Guid orderId,Guid itemId,RequestReturn input,
        ClaimsPrincipal principal,ProfileStore profiles,ConflumixDatabase db,IConfiguration configuration,CancellationToken ct)
    {
        if(db.DataSource is null)return Results.StatusCode(503);
        var profile=await profiles.EnsureAsync(principal,ct);
        if(profile is not {Status:"active"})return Results.Unauthorized();
        var explanation=input.Explanation?.Trim();
        if(string.IsNullOrWhiteSpace(input.ReasonCode)||input.ReasonCode.Length>80||input.Quantity<1||explanation?.Length>2000||
            (input.ReasonCode=="other"&&string.IsNullOrWhiteSpace(explanation)))
            return Results.BadRequest(new{error="Choose a reason, valid quantity and explanation of at most 2000 characters."});
        await using var connection=await db.DataSource.OpenObservedConnectionAsync(ct);
        await using var tx=await connection.BeginTransactionAsync(ct);
        Guid? sellerId=null;int available=0;DateTime? deliveredAt=null;
        await using(var command=new NpgsqlCommand("""
            SELECT sp.user_id,i.quantity,s.delivered_at FROM app.sales_order o
            JOIN app.sales_order_item i ON i.order_id=o.id AND i.id=@item
            JOIN app.seller_profile sp ON sp.id=o.seller_profile_id
            JOIN app.shipment s ON s.order_id=o.id AND s.status='delivered'
            WHERE o.id=@order AND o.buyer_user_id=@buyer AND o.status='completed'
              AND ((o.payment_method='cod' AND o.payment_state IN ('not_collected','offline_recorded'))
                OR (o.payment_method='safepay_sandbox' AND o.payment_state='sandbox_confirmed'))
            FOR UPDATE OF o
            """,connection,tx))
        {
            command.Parameters.AddWithValue("item",itemId);
            command.Parameters.AddWithValue("order",orderId);
            command.Parameters.AddWithValue("buyer",profile.AccountId);
            await using var reader=await command.ExecuteReaderAsync(ct);
            if(await reader.ReadAsync(ct)){sellerId=reader.GetGuid(0);available=reader.GetInt32(1);
                deliveredAt=reader.IsDBNull(2)?null:reader.GetDateTime(2);}
        }
        if(sellerId is null||input.Quantity>available||deliveredAt is null)
        {await tx.RollbackAsync(ct);return Results.Conflict(new{error="This item is not eligible for a return request."});}
        var deadline=TroveReturnPolicy.Deadline(deliveredAt.Value,configuration);
        if(DateTimeOffset.UtcNow>deadline)
        {await tx.RollbackAsync(ct);return Results.Conflict(new{error="The seven-calendar-day return request window has closed.",deadlineUtc=deadline});}
        await using(var reason=new NpgsqlCommand("SELECT 1 FROM ref.return_reason WHERE code=@code AND is_active",connection,tx))
        {
            reason.Parameters.AddWithValue("code",input.ReasonCode);
            if(await reason.ExecuteScalarAsync(ct) is null)
            {await tx.RollbackAsync(ct);return Results.BadRequest(new{error="Choose a supported return reason."});}
        }
        Guid? requestId;
        await using(var command=new NpgsqlCommand("""
            INSERT INTO app.return_request(order_id,order_item_id,requested_by,quantity,reason_code,explanation)
            VALUES(@order,@item,@buyer,@quantity,@reason,@explanation)
            ON CONFLICT(order_item_id) DO NOTHING RETURNING id
            """,connection,tx))
        {
            command.Parameters.AddWithValue("order",orderId);
            command.Parameters.AddWithValue("item",itemId);
            command.Parameters.AddWithValue("buyer",profile.AccountId);
            command.Parameters.AddWithValue("quantity",input.Quantity);
            command.Parameters.AddWithValue("reason",input.ReasonCode!);
            command.Parameters.Add("explanation",NpgsqlTypes.NpgsqlDbType.Text).Value=(object?)explanation??DBNull.Value;
            requestId=await command.ExecuteScalarAsync(ct) as Guid?;
        }
        if(requestId is null){await tx.RollbackAsync(ct);return Results.Conflict(new{error="A return request already exists for this purchased item."});}
        await Event(connection,tx,requestId.Value,profile.AccountId,null,"requested",explanation,ct);
        await NotificationEndpoints.Add(connection,tx,sellerId.Value,"trove","return_status_changed",
            "New TROVE return request","A buyer submitted a return request for your order.",
            "return_request",requestId.Value,$"/dashboard/new-products/orders/{orderId}",
            $"return-request:{requestId}",ct);
        await tx.CommitAsync(ct);
        return Results.Created($"/api/trove/returns/mine",new{id=requestId,status="requested"});
    }
    private static async Task Event(NpgsqlConnection connection,NpgsqlTransaction tx,Guid requestId,
        Guid actor,string? before,string after,string? note,CancellationToken ct)
    {
        await using var command=new NpgsqlCommand("""
            INSERT INTO app.return_request_event(request_id,actor_user_id,from_status,to_status,note)
            VALUES(@request,@actor,@before,@after,@note)
            """,connection,tx);
        command.Parameters.AddWithValue("request",requestId);
        command.Parameters.AddWithValue("actor",actor);
        command.Parameters.Add("before",NpgsqlTypes.NpgsqlDbType.Text).Value=(object?)before??DBNull.Value;
        command.Parameters.AddWithValue("after",after);
        command.Parameters.Add("note",NpgsqlTypes.NpgsqlDbType.Text).Value=(object?)note??DBNull.Value;
        await command.ExecuteNonQueryAsync(ct);
    }
    private static async Task<IResult> Mine(ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase db,CancellationToken ct)
    {
        if(db.DataSource is null)return Results.StatusCode(503);
        var profile=await profiles.EnsureAsync(principal,ct);
        if(profile is not {Status:"active"})return Results.Unauthorized();
        return await List(db,"o.buyer_user_id",profile.AccountId,ct);
    }
    private static async Task<IResult> SellerList(ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase db,CancellationToken ct)
    {
        var seller=await TroveProductEndpoints.ResolveSeller(principal,profiles,db,ct);
        if(seller.Error is not null)return seller.Error;
        return await List(db,"o.store_id",seller.Value!.Value.StoreId,ct);
    }
    private static async Task<IResult> List(ConflumixDatabase db,string scopeColumn,Guid scope,CancellationToken ct)
    {
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var command=new NpgsqlCommand($"""
            SELECT rr.id,rr.order_id,rr.order_item_id,i.title_snapshot,rr.quantity,
              rr.reason_code,rr.explanation,rr.status,rr.decision_reason,
              rr.requested_at,rr.decided_at,rr.return_instructions,rr.return_courier_name,
              rr.return_tracking_reference,rr.received_at,rr.restock_quantity,rr.disposition,
              COALESCE((SELECT f.state FROM app.trove_refund_resolution f WHERE f.return_request_id=rr.id),
                CASE WHEN rr.status IN ('requested','approved') THEN 'not_started' ELSE 'not_required' END),
              (SELECT f.id FROM app.trove_refund_resolution f WHERE f.return_request_id=rr.id),
              COALESCE((SELECT jsonb_agg(jsonb_build_object(
                'fromStatus',e.from_status,'toStatus',e.to_status,'note',e.note,
                'occurredAt',e.occurred_at) ORDER BY e.occurred_at,e.id)
                FROM app.return_request_event e WHERE e.request_id=rr.id),'[]'::jsonb)::text
            FROM app.return_request rr JOIN app.sales_order o ON o.id=rr.order_id
            JOIN app.sales_order_item i ON i.id=rr.order_item_id
            WHERE {scopeColumn}=@scope ORDER BY rr.requested_at DESC,rr.id DESC LIMIT 100
            """,connection);
        command.Parameters.AddWithValue("scope",scope);
        var items=new List<object>();
        await using var reader=await command.ExecuteReaderAsync(ct);
        while(await reader.ReadAsync(ct))items.Add(new{id=reader.GetGuid(0),orderId=reader.GetGuid(1),
            itemId=reader.GetGuid(2),title=reader.GetString(3),quantity=reader.GetInt32(4),
            reasonCode=reader.GetString(5),explanation=reader.IsDBNull(6)?null:reader.GetString(6),
            status=reader.GetString(7),decisionReason=reader.IsDBNull(8)?null:reader.GetString(8),
            requestedAt=reader.GetDateTime(9),decidedAt=reader.IsDBNull(10)?(DateTime?)null:reader.GetDateTime(10),
            instructions=reader.IsDBNull(11)?null:reader.GetString(11),
            courierName=reader.IsDBNull(12)?null:reader.GetString(12),
            trackingReference=reader.IsDBNull(13)?null:reader.GetString(13),
            receivedAt=reader.IsDBNull(14)?(DateTime?)null:reader.GetDateTime(14),
            restockQuantity=reader.IsDBNull(15)?(int?)null:reader.GetInt32(15),
            disposition=reader.IsDBNull(16)?null:reader.GetString(16),
            refundState=reader.GetString(17),refundId=reader.IsDBNull(18)?(Guid?)null:reader.GetGuid(18),
            history=JsonSerializer.Deserialize<JsonElement>(reader.GetString(19))});
        return Results.Ok(new{items});
    }
    private static async Task<IResult> Decide(Guid requestId,DecideReturn input,ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var seller=await TroveProductEndpoints.ResolveSeller(principal,profiles,db,ct);
        if(seller.Error is not null)return seller.Error;
        if(input.Decision is not ("approved" or "rejected")||
            string.IsNullOrWhiteSpace(input.Reason)||input.Reason.Trim().Length>1000||input.Instructions?.Length>2000)
            return Results.BadRequest(new{error="Choose approve or reject and explain the decision."});
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx=await connection.BeginTransactionAsync(ct);
        Guid? buyer=null;
        await using(var command=new NpgsqlCommand("""
            UPDATE app.return_request rr SET status=@decision,decided_by=@seller,
              decision_reason=@reason,return_instructions=@instructions,decided_at=now()
            FROM app.sales_order o WHERE rr.id=@request AND rr.order_id=o.id
              AND o.store_id=@store AND rr.status='requested'
            RETURNING o.buyer_user_id
            """,connection,tx))
        {
            command.Parameters.AddWithValue("decision",input.Decision!);
            command.Parameters.AddWithValue("seller",seller.Value!.Value.UserId);
            command.Parameters.AddWithValue("reason",input.Reason!.Trim());
            command.Parameters.Add("instructions",NpgsqlTypes.NpgsqlDbType.Text).Value=
                input.Decision=="approved"?(object?)input.Instructions?.Trim()??DBNull.Value:DBNull.Value;
            command.Parameters.AddWithValue("request",requestId);
            command.Parameters.AddWithValue("store",seller.Value.Value.StoreId);
            buyer=await command.ExecuteScalarAsync(ct) as Guid?;
        }
        if(buyer is null){await tx.RollbackAsync(ct);return Results.Conflict(new{error="Request is unavailable or already decided."});}
        await Event(connection,tx,requestId,seller.Value!.Value.UserId,"requested",input.Decision!,input.Reason!.Trim(),ct);
        await NotificationEndpoints.Add(connection,tx,buyer.Value,"trove","return_status_changed",
            "TROVE return request updated",$"Your request was {input.Decision} by the seller. View any return instructions in your account.",
            "return_request",requestId,"/account/reviews?tab=returns",$"return-decision:{requestId}",ct);
        await tx.CommitAsync(ct);
        return Results.Ok(new{status=input.Decision});
    }

    private static async Task<IResult> Track(Guid requestId,TrackReturn input,ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        if(db.DataSource is null)return Results.StatusCode(503);
        var profile=await profiles.EnsureAsync(principal,ct);
        if(profile is not {Status:"active"})return Results.Unauthorized();
        var courier=input.CourierName?.Trim();var reference=input.TrackingReference?.Trim();
        if(string.IsNullOrWhiteSpace(courier)||courier.Length>100||string.IsNullOrWhiteSpace(reference)||reference.Length>120)
            return Results.BadRequest(new{error="Enter a courier name and tracking reference."});
        await using var connection=await db.DataSource.OpenObservedConnectionAsync(ct);
        await using var tx=await connection.BeginTransactionAsync(ct);
        await using var update=new NpgsqlCommand("""
            UPDATE app.return_request r SET return_courier_name=@courier,return_tracking_reference=@reference
            FROM app.sales_order o WHERE r.id=@request AND r.order_id=o.id
                AND o.buyer_user_id=@buyer AND r.status='approved'
                AND r.return_tracking_reference IS NULL
            RETURNING o.seller_profile_id
            """,connection,tx);
        update.Parameters.AddWithValue("request",requestId);update.Parameters.AddWithValue("buyer",profile.AccountId);
        update.Parameters.AddWithValue("courier",courier);update.Parameters.AddWithValue("reference",reference);
        if(await update.ExecuteScalarAsync(ct) is not Guid sellerProfileId)
            return Results.Conflict(new{error="Tracking was already saved or this return is unavailable."});
        await using var owner=new NpgsqlCommand("SELECT user_id FROM app.seller_profile WHERE id=@id",connection,tx);
        owner.Parameters.AddWithValue("id",sellerProfileId);
        if(await owner.ExecuteScalarAsync(ct) is Guid sellerId)
            await NotificationEndpoints.Add(connection,tx,sellerId,"trove","return_status_changed",
                "Return shipment recorded","The buyer entered a manual return courier reference.",
                "return_request",requestId,"/dashboard/new-products/reviews",$"return-tracking:{requestId}",ct);
        await tx.CommitAsync(ct);
        return Results.Ok(new{status="approved",trackingReference=reference});
    }

    private static async Task<IResult> Receive(Guid requestId,ReceiveReturn input,ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var seller=await TroveProductEndpoints.ResolveSeller(principal,profiles,db,ct);
        if(seller.Error is not null)return seller.Error;
        var note=input.Note?.Trim();
        if(input.Disposition is not ("restockable" or "damaged")||note?.Length>1000)
            return Results.BadRequest(new{error="Assess the received product as restockable or damaged."});
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx=await connection.BeginTransactionAsync(ct);
        await using var update=new NpgsqlCommand("""
            UPDATE app.return_request r SET status='received',received_at=now(),received_by=@seller,
                disposition=@disposition,restock_quantity=CASE WHEN @disposition='restockable' THEN r.quantity ELSE 0 END,
                assessment_note=@note
            FROM app.sales_order o,app.sales_order_item i
            WHERE r.id=@request AND r.order_id=o.id AND r.order_item_id=i.id
              AND o.store_id=@store AND r.status='approved'
            RETURNING o.id,o.buyer_user_id,o.payment_method,o.payment_state,
                i.listing_id,i.variant_id,r.quantity,i.unit_price
            """,connection,tx);
        update.Parameters.AddWithValue("request",requestId);
        update.Parameters.AddWithValue("seller",seller.Value!.Value.UserId);
        update.Parameters.AddWithValue("store",seller.Value.Value.StoreId);
        update.Parameters.AddWithValue("disposition",input.Disposition!);
        update.Parameters.Add("note",NpgsqlTypes.NpgsqlDbType.Text).Value=(object?)note??DBNull.Value;
        Guid orderId,buyerId;string method,payment;Guid? listingId,variantId;int quantity;decimal unitPrice;
        await using(var row=await update.ExecuteReaderAsync(ct))
        {
            if(!await row.ReadAsync(ct))return Results.Conflict(new{error="Only an approved return owned by this seller can be received once."});
            orderId=row.GetGuid(0);buyerId=row.GetGuid(1);method=row.GetString(2);payment=row.GetString(3);
            listingId=row.IsDBNull(4)?null:row.GetGuid(4);variantId=row.IsDBNull(5)?null:row.GetGuid(5);
            quantity=row.GetInt32(6);unitPrice=row.GetDecimal(7);
        }
        if(input.Disposition=="restockable"&&listingId is Guid listing)
        {
            var table=variantId is null?"app.product_listing":"app.listing_variant";
            var version=variantId is null?"status=case when status='sold_out' then 'published' else status end,version=version+1,":"";
            await using var restock=new NpgsqlCommand($"""
                UPDATE {table} SET stock_quantity=stock_quantity+@quantity,{version}updated_at=now()
                WHERE id=@id
                """,connection,tx);
            restock.Parameters.AddWithValue("quantity",quantity);
            restock.Parameters.AddWithValue("id",variantId??listing);
            if(await restock.ExecuteNonQueryAsync(ct)!=1)
                return Results.Conflict(new{error="The listing is unavailable for restocking; receipt was not saved."});
            if(variantId is not null)
            {
                await using var parent=new NpgsqlCommand("""
                    UPDATE app.product_listing SET status='published',version=version+1,updated_at=now()
                    WHERE id=@listing AND status='sold_out'
                      AND EXISTS(SELECT 1 FROM app.listing_variant v WHERE v.listing_id=@listing
                        AND v.is_active AND v.stock_quantity>0)
                    """,connection,tx);
                parent.Parameters.AddWithValue("listing",listing);
                await parent.ExecuteNonQueryAsync(ct);
            }
        }
        string? refundState=null;
        if(unitPrice>0 && (method=="safepay_sandbox"&&payment=="sandbox_confirmed"||
            method=="cod"&&payment=="offline_recorded"))
        {
            refundState=method=="cod"?"pending_offline":"pending_provider";
            await using var refund=new NpgsqlCommand("""
                INSERT INTO app.trove_refund_resolution(order_id,return_request_id,amount_minor,state,method)
                VALUES(@order,@request,@amount,@state,@method)
                """,connection,tx);
            refund.Parameters.AddWithValue("order",orderId);refund.Parameters.AddWithValue("request",requestId);
            refund.Parameters.AddWithValue("amount",checked((long)decimal.Round(unitPrice*quantity*100,0)));
            refund.Parameters.AddWithValue("state",refundState);refund.Parameters.AddWithValue("method",method);
            await refund.ExecuteNonQueryAsync(ct);
        }
        await Event(connection,tx,requestId,seller.Value.Value.UserId,"approved","received",note,ct);
        await NotificationEndpoints.Add(connection,tx,buyerId,"trove","return_status_changed",
            "Returned item received",refundState is null?
                "The seller confirmed receipt. No collected payment requires a refund.":
                "The seller confirmed receipt. The refund remains pending separate financial resolution.",
            "return_request",requestId,"/account/reviews?tab=returns",$"return-received:{requestId}",ct);
        await tx.CommitAsync(ct);
        return Results.Ok(new{status="received",restocked=input.Disposition=="restockable"?quantity:0,refundState});
    }

    private static async Task<IResult> Complete(Guid requestId,ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var seller=await TroveProductEndpoints.ResolveSeller(principal,profiles,db,ct);
        if(seller.Error is not null)return seller.Error;
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx=await connection.BeginTransactionAsync(ct);
        await using var update=new NpgsqlCommand("""
            UPDATE app.return_request r SET status='completed'
            FROM app.sales_order o WHERE r.id=@request AND r.order_id=o.id
              AND o.store_id=@store AND r.status='received'
              AND NOT EXISTS(SELECT 1 FROM app.trove_refund_resolution f
                 WHERE f.return_request_id=r.id AND f.state IN ('pending_offline','pending_provider'))
            RETURNING o.buyer_user_id
            """,connection,tx);
        update.Parameters.AddWithValue("request",requestId);
        update.Parameters.AddWithValue("store",seller.Value!.Value.StoreId);
        if(await update.ExecuteScalarAsync(ct) is not Guid buyerId)
            return Results.Conflict(new{error="Complete receipt and resolve any refund obligation first."});
        await Event(connection,tx,requestId,seller.Value.Value.UserId,"received","completed",null,ct);
        await NotificationEndpoints.Add(connection,tx,buyerId,"trove","return_status_changed",
            "TROVE return completed","The seller completed your recorded return.",
            "return_request",requestId,"/account/reviews?tab=returns",$"return-completed:{requestId}",ct);
        await tx.CommitAsync(ct);
        return Results.Ok(new{status="completed"});
    }
}
