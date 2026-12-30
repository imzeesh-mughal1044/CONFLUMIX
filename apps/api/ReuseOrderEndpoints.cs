using System.Security.Claims;
using Npgsql;

namespace Conflumix.Api;

public static class ReuseOrderEndpoints
{
    private sealed record CancelRequest(string Reason,int Version);
    public static IEndpointRouteBuilder MapReuseOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var buyer=app.MapGroup("/api/reuse/orders").RequireAuthorization().RequireRateLimiting("seller");
        buyer.MapGet("",(ClaimsPrincipal p,ProfileStore s,ConflumixDatabase d,CancellationToken ct)=>List(p,s,d,false,ct));
        buyer.MapGet("/{id:guid}",(Guid id,ClaimsPrincipal p,ProfileStore s,ConflumixDatabase d,CancellationToken ct)=>Get(id,p,s,d,false,ct));
        buyer.MapPost("/{id:guid}/cancel",Cancel);
        buyer.MapPost("/{id:guid}/verify-safepay",VerifySafepay);
        buyer.MapPost("/{id:guid}/resume-safepay",ResumeSafepay);
        var seller=app.MapGroup("/api/seller/reuse/orders").RequireAuthorization().RequireRateLimiting("seller");
        seller.MapGet("",(ClaimsPrincipal p,ProfileStore s,ConflumixDatabase d,CancellationToken ct)=>List(p,s,d,true,ct));
        seller.MapGet("/{id:guid}",(Guid id,ClaimsPrincipal p,ProfileStore s,ConflumixDatabase d,CancellationToken ct)=>Get(id,p,s,d,true,ct));
        seller.MapPost("/{id:guid}/cancel",Cancel);
        seller.MapPost("/{id:guid}/record-cash-settlement",SettleCash);
        return app;
    }

    private static async Task<(Guid? Id,IResult? Error)> Account(ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase database,CancellationToken ct)
    {
        if(database.DataSource is null)return(null,Results.StatusCode(503));
        var profile=await profiles.EnsureAsync(principal,ct);
        return profile is {Status:"active"}?(profile.AccountId,null):(null,Results.Unauthorized());
    }

    private static async Task<IResult> List(ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase database,bool sellerView,CancellationToken ct)
    {
        var actor=await Account(principal,profiles,database,ct);
        if(actor.Error is not null)return actor.Error;
        await using var db=await database.DataSource!.OpenObservedConnectionAsync(ct);
        var column=sellerView?"seller_user_id":"buyer_user_id";
        var professionalOnly=sellerView?"AND store_id IS NOT NULL":"";
        await using var cmd=new NpgsqlCommand($"""
            SELECT id,reference,title_snapshot,condition_snapshot,status,payment_state,
              payment_method,delivery_method,agreed_price,delivery_charge,total,quantity,
              created_at,version,
              (SELECT r.status FROM app.return_request r WHERE r.reuse_transaction_id=app.reuse_transaction.id),
              (SELECT s.status FROM app.shipment s WHERE s.reuse_transaction_id=app.reuse_transaction.id)
              FROM app.reuse_transaction
            WHERE {column}=@actor {professionalOnly} ORDER BY created_at DESC,id DESC LIMIT 50
            """,db);
        cmd.Parameters.AddWithValue("actor",actor.Id!.Value);
        var items=new List<object>();
        await using(var rows=await cmd.ExecuteReaderAsync(ct))
        while(await rows.ReadAsync(ct))items.Add(new{
            id=rows.GetGuid(0),reference=rows.GetString(1),title=rows.IsDBNull(2)?"RELAY item":rows.GetString(2),
            condition=rows.IsDBNull(3)?null:rows.GetString(3),status=rows.GetString(4),
            paymentState=rows.GetString(5),paymentMethod=rows.IsDBNull(6)?null:rows.GetString(6),
            deliveryMethod=rows.IsDBNull(7)?null:rows.GetString(7),
            agreedPrice=rows.GetDecimal(8),deliveryCharge=rows.GetDecimal(9),
            total=rows.IsDBNull(10)?rows.GetDecimal(8):rows.GetDecimal(10),quantity=rows.GetInt32(11),
            createdAt=rows.GetDateTime(12),version=rows.GetInt32(13),
            returnStatus=rows.IsDBNull(14)?null:rows.GetString(14),
            shipmentStatus=rows.IsDBNull(15)?null:rows.GetString(15)
        });
        await using var summaryCmd=new NpgsqlCommand($"""
            SELECT count(*),count(*) FILTER (WHERE status='pending'),
              count(*) FILTER (WHERE status='purchased'),
              count(*) FILTER (WHERE status='purchased' AND EXISTS (
                SELECT 1 FROM app.shipment s WHERE s.reuse_transaction_id=t.id
                  AND s.status IN ('processing','dispatched','out_for_delivery'))),
              count(*) FILTER (WHERE status='completed'),
              count(*) FILTER (WHERE status='cancelled'),
              count(*) FILTER (WHERE payment_state='not_collected'),
              count(*) FILTER (WHERE payment_state='pending_sandbox'),
              count(*) FILTER (WHERE payment_state IN ('sandbox_confirmed','offline_recorded')),
              coalesce(sum(total) FILTER (WHERE status='completed' AND payment_state IN ('sandbox_confirmed','offline_recorded')),0)
            FROM app.reuse_transaction t WHERE {column}=@actor {professionalOnly}
            """,db);
        summaryCmd.Parameters.AddWithValue("actor",actor.Id.Value);
        await using var summaryRows=await summaryCmd.ExecuteReaderAsync(ct);
        await summaryRows.ReadAsync(ct);
        var summary=new { total=summaryRows.GetInt64(0),pending=summaryRows.GetInt64(1),open=summaryRows.GetInt64(2),
            processing=summaryRows.GetInt64(3),completed=summaryRows.GetInt64(4),cancelled=summaryRows.GetInt64(5),
            cashUncollected=summaryRows.GetInt64(6),sandboxPending=summaryRows.GetInt64(7),
            paymentsRecorded=summaryRows.GetInt64(8),
            collectedCompletedOrderValue=summaryRows.GetDecimal(9) };
        return Results.Ok(new{items,role=sellerView?"seller":"buyer",summary});
    }

    private static async Task<IResult> Get(Guid id,ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase database,bool sellerView,CancellationToken ct)
    {
        var actor=await Account(principal,profiles,database,ct);
        if(actor.Error is not null)return actor.Error;
        await using var db=await database.DataSource!.OpenObservedConnectionAsync(ct);
        var column=sellerView?"seller_user_id":"buyer_user_id";
        var privateBeneficiary=!sellerView&&await HavenContributionEndpoints.IsSponsoredOrder(db,id,ct);
        await using var cmd=new NpgsqlCommand($"""
            SELECT t.id,t.reference,t.listing_id,t.reservation_id,t.offer_id,t.title_snapshot,
              t.condition_snapshot,t.status,t.payment_state,t.payment_method,t.delivery_method,
              t.original_asking_price,t.agreed_price,t.quantity,t.delivery_charge,t.total,
              t.address_snapshot::text,t.recipient_name_snapshot,t.contact_email_snapshot,
              t.contact_phone_snapshot,t.created_at,t.updated_at,t.completed_at,t.version,
              t.cancellation_reason,t.original_delivery_from,t.original_delivery_to,
              s.id,s.status,s.tracking_reference
            FROM app.reuse_transaction t LEFT JOIN app.shipment s ON s.reuse_transaction_id=t.id
            WHERE t.id=@id AND t.{column}=@actor
            """,db);
        cmd.Parameters.AddWithValue("id",id);cmd.Parameters.AddWithValue("actor",actor.Id!.Value);
        Guid? shipmentId;object order;
        await using(var row=await cmd.ExecuteReaderAsync(ct))
        {
            if(!await row.ReadAsync(ct))return Results.NotFound();
            shipmentId=row.IsDBNull(27)?null:row.GetGuid(27);
            order=new{id=row.GetGuid(0),reference=row.GetString(1),listingId=row.GetGuid(2),
                reservationId=row.IsDBNull(3)?null:(Guid?)row.GetGuid(3),offerId=row.IsDBNull(4)?null:(Guid?)row.GetGuid(4),
                title=row.IsDBNull(5)?"RELAY item":row.GetString(5),
                condition=row.IsDBNull(6)?null:row.GetString(6),status=row.GetString(7),
                paymentState=row.GetString(8),paymentMethod=row.IsDBNull(9)?null:row.GetString(9),
                deliveryMethod=row.IsDBNull(10)?null:row.GetString(10),
                originalAskingPrice=row.IsDBNull(11)?null:(decimal?)row.GetDecimal(11),
                agreedPrice=row.GetDecimal(12),quantity=row.GetInt32(13),deliveryCharge=row.GetDecimal(14),
                total=row.IsDBNull(15)?row.GetDecimal(12):row.GetDecimal(15),
                address=privateBeneficiary||row.IsDBNull(16)?null:row.GetString(16),
                recipientName=privateBeneficiary?"Beneficiary organization":row.IsDBNull(17)?null:row.GetString(17),
                contactEmail=privateBeneficiary||row.IsDBNull(18)?null:row.GetString(18),
                contactPhone=privateBeneficiary||row.IsDBNull(19)?null:row.GetString(19),
                createdAt=row.GetDateTime(20),updatedAt=row.GetDateTime(21),
                completedAt=row.IsDBNull(22)?null:(DateTime?)row.GetDateTime(22),
                version=row.GetInt32(23),cancellationReason=row.IsDBNull(24)?null:row.GetString(24),
                estimateFrom=row.IsDBNull(25)?null:(DateOnly?)row.GetFieldValue<DateOnly>(25),
                estimateTo=row.IsDBNull(26)?null:(DateOnly?)row.GetFieldValue<DateOnly>(26),
                shipmentStatus=row.IsDBNull(28)?null:row.GetString(28),
                trackingReference=row.IsDBNull(29)?null:row.GetString(29)};
        }
        var history=new List<object>();
        await using(var events=new NpgsqlCommand("""
            SELECT from_status,to_status,note,occurred_at
            FROM app.reuse_transaction_event WHERE transaction_id=@id
            ORDER BY occurred_at,id
            """,db))
        {events.Parameters.AddWithValue("id",id);
            await using var rows=await events.ExecuteReaderAsync(ct);
            while(await rows.ReadAsync(ct))history.Add(new{from=rows.IsDBNull(0)?null:rows.GetString(0),
                to=rows.GetString(1),note=rows.IsDBNull(2)?null:rows.GetString(2),at=rows.GetDateTime(3)});}
        return Results.Ok(new{order,history,shipmentId,role=sellerView?"seller":"buyer"});
    }

    private static async Task<IResult> Cancel(Guid id,CancelRequest request,ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase database,CancellationToken ct)
    {
        if(request.Version<1||string.IsNullOrWhiteSpace(request.Reason)||request.Reason.Trim().Length is < 5 or > 500)
            return Results.BadRequest(new{error="Give a cancellation reason of 5–500 characters and current version."});
        var actor=await Account(principal,profiles,database,ct);
        if(actor.Error is not null)return actor.Error;
        await using var db=await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx=await db.BeginTransactionAsync(ct);
        Guid listingId,buyerId,sellerId;string status,paymentState;int quantity,version;
        await using(var cmd=new NpgsqlCommand("""
            SELECT listing_id,buyer_user_id,seller_user_id,status,payment_state,quantity,version
            FROM app.reuse_transaction WHERE id=@id
              AND (buyer_user_id=@actor OR seller_user_id=@actor) FOR UPDATE
            """,db,tx))
        {cmd.Parameters.AddWithValue("id",id);cmd.Parameters.AddWithValue("actor",actor.Id!.Value);
            await using var row=await cmd.ExecuteReaderAsync(ct);
            if(!await row.ReadAsync(ct))return Results.NotFound();
            listingId=row.GetGuid(0);buyerId=row.GetGuid(1);sellerId=row.GetGuid(2);
            status=row.GetString(3);paymentState=row.GetString(4);quantity=row.GetInt32(5);version=row.GetInt32(6);}
        if(version!=request.Version)return Results.Conflict(new{error="Order changed. Refresh before cancelling."});
        if(status is not ("pending" or "purchased")||paymentState!="not_collected")
            return Results.Conflict(new{error="This order needs the payment or post-purchase cancellation process."});
        await using(var delivery=new NpgsqlCommand("""
            SELECT status FROM app.shipment WHERE reuse_transaction_id=@id
            """,db,tx))
        {delivery.Parameters.AddWithValue("id",id);
            if(await delivery.ExecuteScalarAsync(ct) is string stage && stage is not ("placed" or "confirmed"))
                return Results.Conflict(new{error="Dispatched orders need a return or delivery resolution."});}
        await using(var cmd=new NpgsqlCommand("""
            UPDATE app.reuse_listing SET quantity=quantity+@qty,
              status=CASE WHEN status IN ('sold','reserved') AND NOT EXISTS(
                SELECT 1 FROM app.reuse_reservation r WHERE r.listing_id=@listing AND r.status='active')
                THEN 'active' ELSE status END,
              version=version+1,updated_at=now() WHERE id=@listing
            """,db,tx))
        {cmd.Parameters.AddWithValue("qty",quantity);cmd.Parameters.AddWithValue("listing",listingId);
            if(await cmd.ExecuteNonQueryAsync(ct)!=1)return Results.Conflict(new{error="The listing changed."});}
        await using(var cmd=new NpgsqlCommand("""
            UPDATE app.reuse_transaction SET status='cancelled',payment_state='voided',cancelled_by=@actor,
              cancellation_reason=@reason,inventory_restored_at=now(),updated_at=now(),version=version+1
            WHERE id=@id AND version=@version AND inventory_restored_at IS NULL;
            UPDATE app.shipment SET status='cancelled',updated_at=now(),version=version+1
            WHERE reuse_transaction_id=@id AND status IN ('placed','confirmed');
            """,db,tx))
        {cmd.Parameters.AddWithValue("id",id);cmd.Parameters.AddWithValue("version",version);
            cmd.Parameters.AddWithValue("actor",actor.Id.Value);cmd.Parameters.AddWithValue("reason",request.Reason.Trim());
            await cmd.ExecuteNonQueryAsync(ct);}
        await using(var payment=new NpgsqlCommand("""
            UPDATE app.payment SET state='voided',updated_at=now()
            WHERE mode='reuse' AND subject_type='reuse_transaction' AND subject_id=@id
              AND state='not_collected'
            """,db,tx))
        {payment.Parameters.AddWithValue("id",id);await payment.ExecuteNonQueryAsync(ct);}
        await using(var history=new NpgsqlCommand("""
            INSERT INTO app.reuse_transaction_event
              (transaction_id,from_status,to_status,actor_user_id,note)
            VALUES(@id,@from,'cancelled',@actor,@reason)
            """,db,tx))
        {history.Parameters.AddWithValue("id",id);history.Parameters.AddWithValue("from",status);
            history.Parameters.AddWithValue("actor",actor.Id.Value);history.Parameters.AddWithValue("reason",request.Reason.Trim());
            await history.ExecuteNonQueryAsync(ct);}
        var recipient=actor.Id==buyerId?sellerId:buyerId;
        await NotificationEndpoints.Add(db,tx,recipient,"reuse","reuse_order_status",
            "RELAY order cancelled","The order was cancelled before fulfillment and availability was restored.",
            "reuse_transaction",id,$"/account/reuse/orders/{id}",$"reuse-order:{id}:cancelled:{recipient}",ct);
        await tx.CommitAsync(ct);
        return Results.Ok(new{status="cancelled",version=version+1});
    }

    private static async Task<IResult> SettleCash(Guid id,ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase database,CancellationToken ct)
    {
        var actor=await Account(principal,profiles,database,ct);
        if(actor.Error is not null)return actor.Error;
        await using var db=await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx=await db.BeginTransactionAsync(ct);
        await using var cmd=new NpgsqlCommand("""
            UPDATE app.reuse_transaction SET payment_state='offline_recorded',
              offline_settled_at=now(),updated_at=now(),version=version+1
            WHERE id=@id AND seller_user_id=@seller AND status='completed'
              AND payment_method IN ('cod','cash_handover') AND payment_state='not_collected'
            RETURNING buyer_user_id
            """,db,tx);
        cmd.Parameters.AddWithValue("id",id);cmd.Parameters.AddWithValue("seller",actor.Id!.Value);
        if(await cmd.ExecuteScalarAsync(ct) is not Guid buyerId)
            return Results.Conflict(new{error="Cash can be recorded once after the completed handover or delivery."});
        await using(var payment=new NpgsqlCommand("""
            UPDATE app.payment SET state='offline_recorded',updated_at=now()
            WHERE mode='reuse' AND subject_type='reuse_transaction' AND subject_id=@id
              AND state='not_collected'
            """,db,tx))
        {payment.Parameters.AddWithValue("id",id);await payment.ExecuteNonQueryAsync(ct);}
        await NotificationEndpoints.Add(db,tx,buyerId,"reuse","reuse_order_status",
            "RELAY cash recorded","The seller recorded offline cash settlement for your completed order.",
            "reuse_transaction",id,$"/account/reuse/orders/{id}",$"reuse-order:{id}:cash-recorded",ct);
        await tx.CommitAsync(ct);
        return Results.Ok(new{paymentState="offline_recorded"});
    }

    private static async Task<IResult> VerifySafepay(Guid id,ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase database,SafepaySandboxClient safepay,CancellationToken ct)
    {
        var actor=await Account(principal,profiles,database,ct);
        if(actor.Error is not null)return actor.Error;
        if(!safepay.IsConfigured)return Results.StatusCode(503);
        await using var db=await database.DataSource!.OpenObservedConnectionAsync(ct);
        try
        {
            var result=await ReuseSafepayLifecycle.VerifyForBuyer(db,safepay,id,actor.Id!.Value,ct);
            return result is null?Results.NotFound():Results.Ok(result);
        }
        catch(Exception error) when(error is HttpRequestException or TaskCanceledException or
            InvalidOperationException or System.Text.Json.JsonException)
        {return Results.Problem("Safepay verification is temporarily unavailable. Retry from this order.",statusCode:503);}
    }

    private static async Task<IResult> ResumeSafepay(Guid id,ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase database,SafepaySandboxClient safepay,CancellationToken ct)
    {
        var actor=await Account(principal,profiles,database,ct);
        if(actor.Error is not null)return actor.Error;
        if(!safepay.IsConfigured)return Results.StatusCode(503);
        await using var db=await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var cmd=new NpgsqlCommand("""
            SELECT a.tracker_token FROM app.payment_attempt a
            JOIN app.reuse_transaction t ON t.id=a.reuse_transaction_id
            WHERE t.id=@id AND t.buyer_user_id=@buyer AND t.payment_state='pending_sandbox'
              AND a.state='pending' AND a.tracker_token IS NOT NULL
            ORDER BY a.started_at DESC LIMIT 1
            """,db);
        cmd.Parameters.AddWithValue("id",id);cmd.Parameters.AddWithValue("buyer",actor.Id!.Value);
        if(await cmd.ExecuteScalarAsync(ct) is not string tracker)
            return Results.Conflict(new{error="No resumable Sandbox checkout exists for this order."});
        try{return Results.Ok(new{checkoutUrl=await safepay.ResumeAsync(id,tracker,"reuse",ct)});}
        catch(Exception error) when(error is HttpRequestException or TaskCanceledException or
            InvalidOperationException or System.Text.Json.JsonException)
        {return Results.Problem("Safepay checkout is temporarily unavailable.",statusCode:503);}
    }
}
