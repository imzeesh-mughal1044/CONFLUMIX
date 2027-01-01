using System.Security.Claims;
using Npgsql;

namespace Conflumix.Api;

public static class ReuseReturnEndpoints
{
    private sealed record RequestBody(string ReasonCode,string? Explanation);
    private sealed record ReturnDecision(string Decision,string Reason,string? Instructions);
    private sealed record Courier(string Name,string Reference);
    private sealed record Receipt(string Disposition,string AssessmentNote,bool ConditionConfirmed);
    private sealed record Offline(string Method,string Reference);
    private static readonly string[] LateClaims=["damaged_product","description_mismatch","quality_issue","wrong_product"];
    private static int NormalWindowDays(IConfiguration configuration)
    {
        var days=configuration.GetValue<int>("Reuse:ProfessionalReturnWindowDays");
        if(days is < 1 or > 90) throw new InvalidOperationException("Reuse:ProfessionalReturnWindowDays must be between 1 and 90.");
        return days;
    }
    public static IEndpointRouteBuilder MapReuseReturnEndpoints(this IEndpointRouteBuilder app)
    {
        var buyer=app.MapGroup("/api/reuse/orders/{orderId:guid}/returns")
            .RequireAuthorization().RequireRateLimiting("seller");
        buyer.MapGet("",(Guid orderId,ClaimsPrincipal p,ProfileStore s,ConflumixDatabase d,IConfiguration c,CancellationToken ct)=>
            List(orderId,p,s,d,c,false,ct));
        buyer.MapPost("",Request);
        buyer.MapPost("/{requestId:guid}/courier",AddCourier);
        var seller=app.MapGroup("/api/seller/reuse/orders/{orderId:guid}/returns")
            .RequireAuthorization().RequireRateLimiting("seller");
        seller.MapGet("",(Guid orderId,ClaimsPrincipal p,ProfileStore s,ConflumixDatabase d,IConfiguration c,CancellationToken ct)=>
            List(orderId,p,s,d,c,true,ct));
        seller.MapPost("/{requestId:guid}/decision",Decide);
        seller.MapPost("/{requestId:guid}/receive",Receive);
        seller.MapPost("/{requestId:guid}/complete",Complete);
        seller.MapPost("/{requestId:guid}/record-offline-refund",RecordOffline);
        return app;
    }
    private static async Task<(Guid? Id,IResult? Error)> Account(ClaimsPrincipal p,ProfileStore profiles,
        ConflumixDatabase database,CancellationToken ct)
    {if(database.DataSource is null)return(null,Results.StatusCode(503));
        var user=await profiles.EnsureAsync(p,ct);
        return user is {Status:"active"}?(user.AccountId,null):(null,Results.Unauthorized());}
    private static async Task<IResult> List(Guid orderId,ClaimsPrincipal p,ProfileStore profiles,
        ConflumixDatabase database,IConfiguration configuration,bool seller,CancellationToken ct)
    {
        var account=await Account(p,profiles,database,ct);if(account.Error is not null)return account.Error;
        await using var db=await database.DataSource!.OpenObservedConnectionAsync(ct);
        var owner=seller?"t.seller_user_id":"t.buyer_user_id";
        await using var cmd=new NpgsqlCommand($"""
            SELECT t.status,t.completed_at,t.quantity,t.payment_state,t.agreed_price,
              r.id,r.status,r.reason_code,r.explanation,r.requested_at,r.decision_reason,
              r.return_instructions,r.return_courier_name,r.return_tracking_reference,
              r.received_at,r.disposition,r.assessment_note,f.id,f.state,f.amount_minor
            FROM app.reuse_transaction t
            LEFT JOIN app.return_request r ON r.reuse_transaction_id=t.id
            LEFT JOIN app.reuse_refund_resolution f ON f.return_request_id=r.id
            WHERE t.id=@order AND {owner}=@actor
            """,db);
        cmd.Parameters.AddWithValue("order",orderId);cmd.Parameters.AddWithValue("actor",account.Id!.Value);
        await using var row=await cmd.ExecuteReaderAsync(ct);
        if(!await row.ReadAsync(ct))return Results.NotFound();
        var complete=row.IsDBNull(1)?(DateTime?)null:row.GetDateTime(1);
        return Results.Ok(new{orderId,orderStatus=row.GetString(0),completedAt=complete,
            returnDeadline=complete?.AddDays(NormalWindowDays(configuration)),normalWindowOpen=complete is DateTime at && at.AddDays(NormalWindowDays(configuration))>=DateTime.UtcNow,
            lateClaimReasons=LateClaims,quantity=row.GetInt32(2),paymentState=row.GetString(3),
            agreedPrice=row.GetDecimal(4),request=row.IsDBNull(5)?null:(object)new{
                id=row.GetGuid(5),status=row.GetString(6),reasonCode=row.GetString(7),
                explanation=row.IsDBNull(8)?null:row.GetString(8),requestedAt=row.GetDateTime(9),
                decisionReason=row.IsDBNull(10)?null:row.GetString(10),
                instructions=row.IsDBNull(11)?null:row.GetString(11),
                courierName=row.IsDBNull(12)?null:row.GetString(12),
                courierReference=row.IsDBNull(13)?null:row.GetString(13),
                receivedAt=row.IsDBNull(14)?(DateTime?)null:row.GetDateTime(14),
                disposition=row.IsDBNull(15)?null:row.GetString(15),
                assessmentNote=row.IsDBNull(16)?null:row.GetString(16),
                refundId=row.IsDBNull(17)?(Guid?)null:row.GetGuid(17),
                refundState=row.IsDBNull(18)?null:row.GetString(18),
                refundAmountMinor=row.IsDBNull(19)?(long?)null:row.GetInt64(19)}});
    }
    private static async Task<IResult> Request(Guid orderId,RequestBody input,ClaimsPrincipal p,
        ProfileStore profiles,ConflumixDatabase database,IConfiguration configuration,CancellationToken ct)
    {
        if(string.IsNullOrWhiteSpace(input.ReasonCode)||input.Explanation?.Length>2000)
            return Results.BadRequest(new{error="Choose a reason and provide a concise explanation."});
        var account=await Account(p,profiles,database,ct);if(account.Error is not null)return account.Error;
        await using var db=await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx=await db.BeginTransactionAsync(ct);
        Guid sellerId;DateTime? completed;string status;int quantity;
        await using(var cmd=new NpgsqlCommand("""
            SELECT seller_user_id,status,completed_at,quantity
            FROM app.reuse_transaction WHERE id=@id AND buyer_user_id=@buyer FOR UPDATE
            """,db,tx))
        {cmd.Parameters.AddWithValue("id",orderId);cmd.Parameters.AddWithValue("buyer",account.Id!.Value);
            await using var row=await cmd.ExecuteReaderAsync(ct);if(!await row.ReadAsync(ct))return Results.NotFound();
            sellerId=row.GetGuid(0);status=row.GetString(1);
            completed=row.IsDBNull(2)?null:row.GetDateTime(2);quantity=row.GetInt32(3);}
        if(status!="completed"||completed is null)
            return Results.Conflict(new{error="A return can be requested after confirmed delivery or handover."});
        if(completed.Value.AddDays(NormalWindowDays(configuration))<DateTime.UtcNow&&!LateClaims.Contains(input.ReasonCode))
            return Results.Conflict(new{error=$"The {NormalWindowDays(configuration)}-day return window closed. Defect and description claims remain reviewable."});
        await using(var reason=new NpgsqlCommand("SELECT 1 FROM ref.return_reason WHERE code=@code",db,tx))
        {reason.Parameters.AddWithValue("code",input.ReasonCode);
            if(await reason.ExecuteScalarAsync(ct) is null)return Results.BadRequest(new{error="Choose a valid return reason."});}
        Guid requestId;
        try
        {
            await using var cmd=new NpgsqlCommand("""
                INSERT INTO app.return_request(reuse_transaction_id,requested_by,quantity,reason_code,explanation)
                VALUES(@order,@buyer,@qty,@reason,@explanation) RETURNING id
                """,db,tx);
            cmd.Parameters.AddWithValue("order",orderId);cmd.Parameters.AddWithValue("buyer",account.Id.Value);
            cmd.Parameters.AddWithValue("qty",quantity);cmd.Parameters.AddWithValue("reason",input.ReasonCode);
            cmd.Parameters.AddWithValue("explanation",(object?)input.Explanation?.Trim()??DBNull.Value);
            requestId=(Guid)(await cmd.ExecuteScalarAsync(ct))!;
        }
        catch(PostgresException ex) when(ex.SqlState=="23505")
        {return Results.Conflict(new{error="A return request already exists for this order."});}
        await Event(db,tx,requestId,account.Id.Value,null,"requested",input.Explanation,ct);
        await Notify(db,tx,sellerId,requestId,orderId,"RELAY return requested",
            "A buyer requested a return. Review the reason and transaction history.","requested",ct);
        await tx.CommitAsync(ct);return Results.Created($"/api/reuse/orders/{orderId}/returns",new{requestId,status="requested"});
    }
    private static async Task<IResult> Decide(Guid orderId,Guid requestId,ReturnDecision input,
        ClaimsPrincipal p,ProfileStore profiles,ConflumixDatabase database,CancellationToken ct)
    {
        if(input.Decision is not ("approved" or "rejected")||
           string.IsNullOrWhiteSpace(input.Reason)||input.Reason.Trim().Length is < 5 or > 1000||
           (input.Decision=="approved"&&(string.IsNullOrWhiteSpace(input.Instructions)||
               input.Instructions.Trim().Length is < 5 or > 2000)))
            return Results.BadRequest(new{error="Provide a decision, reason and return instructions when approving."});
        var account=await Account(p,profiles,database,ct);if(account.Error is not null)return account.Error;
        await using var db=await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx=await db.BeginTransactionAsync(ct);
        await using var cmd=new NpgsqlCommand("""
            UPDATE app.return_request r SET status=@decision,decided_by=@seller,
              decision_reason=@reason,decided_at=now(),return_instructions=@instructions
            FROM app.reuse_transaction t WHERE r.id=@request AND r.reuse_transaction_id=t.id
              AND t.id=@order AND t.seller_user_id=@seller AND t.status='completed'
              AND r.status='requested' RETURNING t.buyer_user_id
            """,db,tx);
        cmd.Parameters.AddWithValue("request",requestId);cmd.Parameters.AddWithValue("order",orderId);
        cmd.Parameters.AddWithValue("seller",account.Id!.Value);cmd.Parameters.AddWithValue("decision",input.Decision);
        cmd.Parameters.AddWithValue("reason",input.Reason.Trim());
        cmd.Parameters.AddWithValue("instructions",(object?)input.Instructions?.Trim()??DBNull.Value);
        if(await cmd.ExecuteScalarAsync(ct) is not Guid buyerId)
            return Results.Conflict(new{error="Return request changed or is not owned by this seller."});
        await Event(db,tx,requestId,account.Id.Value,"requested",input.Decision,input.Reason,ct);
        await Notify(db,tx,buyerId,requestId,orderId,$"RELAY return {input.Decision}",
            input.Decision=="approved"?"Read the seller's return instructions before sending the item.":
              "Review the seller's recorded decision and reason.",input.Decision,ct);
        await tx.CommitAsync(ct);return Results.Ok(new{status=input.Decision});
    }
    private static async Task<IResult> AddCourier(Guid orderId,Guid requestId,Courier input,
        ClaimsPrincipal p,ProfileStore profiles,ConflumixDatabase database,CancellationToken ct)
    {
        if(string.IsNullOrWhiteSpace(input.Name)||string.IsNullOrWhiteSpace(input.Reference)||
           input.Name.Length>100||input.Reference.Length>120)
            return Results.BadRequest(new{error="Enter a courier name and reference."});
        var account=await Account(p,profiles,database,ct);if(account.Error is not null)return account.Error;
        await using var db=await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx=await db.BeginTransactionAsync(ct);
        await using var cmd=new NpgsqlCommand("""
            UPDATE app.return_request r SET return_courier_name=@name,return_tracking_reference=@ref
            FROM app.reuse_transaction t WHERE r.id=@request AND r.reuse_transaction_id=t.id
              AND t.id=@order AND t.buyer_user_id=@buyer AND r.status='approved'
              AND r.return_tracking_reference IS NULL RETURNING t.seller_user_id
            """,db,tx);
        cmd.Parameters.AddWithValue("request",requestId);cmd.Parameters.AddWithValue("order",orderId);
        cmd.Parameters.AddWithValue("buyer",account.Id!.Value);cmd.Parameters.AddWithValue("name",input.Name.Trim());
        cmd.Parameters.AddWithValue("ref",input.Reference.Trim());
        if(await cmd.ExecuteScalarAsync(ct) is not Guid sellerId)
            return Results.Conflict(new{error="Tracking can be recorded once for an approved return."});
        await Notify(db,tx,sellerId,requestId,orderId,"RELAY return is on its way",
            "The buyer recorded a return courier and tracking reference.","courier",ct);
        await tx.CommitAsync(ct);
        return Results.Ok(new{recorded=true});
    }
    private static async Task<IResult> Receive(Guid orderId,Guid requestId,Receipt input,
        ClaimsPrincipal p,ProfileStore profiles,ConflumixDatabase database,CancellationToken ct)
    {
        if(input.Disposition is not ("restockable" or "damaged")||
           string.IsNullOrWhiteSpace(input.AssessmentNote)||input.AssessmentNote.Trim().Length is < 5 or > 1000||
           (input.Disposition=="restockable"&&!input.ConditionConfirmed))
            return Results.BadRequest(new{error="Assess the returned item's actual condition before receipt."});
        var account=await Account(p,profiles,database,ct);if(account.Error is not null)return account.Error;
        await using var db=await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx=await db.BeginTransactionAsync(ct);
        Guid buyerId,listingId;string payment,method,condition;int quantity;decimal price;
        await using(var cmd=new NpgsqlCommand("""
            UPDATE app.return_request r SET status='received',received_at=now(),received_by=@seller,
              disposition=@disposition,restock_quantity=CASE WHEN @disposition='restockable' THEN r.quantity ELSE 0 END,
              assessment_note=@note
            FROM app.reuse_transaction t WHERE r.id=@request AND r.reuse_transaction_id=t.id
              AND t.id=@order AND t.seller_user_id=@seller AND t.status='completed'
              AND r.status='approved'
            RETURNING t.buyer_user_id,t.listing_id,t.payment_state,t.payment_method,
              t.condition_snapshot,r.quantity,t.agreed_price
            """,db,tx))
        {cmd.Parameters.AddWithValue("request",requestId);cmd.Parameters.AddWithValue("order",orderId);
            cmd.Parameters.AddWithValue("seller",account.Id!.Value);cmd.Parameters.AddWithValue("disposition",input.Disposition);
            cmd.Parameters.AddWithValue("note",input.AssessmentNote.Trim());
            await using var row=await cmd.ExecuteReaderAsync(ct);
            if(!await row.ReadAsync(ct))return Results.Conflict(new{error="Only an approved return can be received once."});
            buyerId=row.GetGuid(0);listingId=row.GetGuid(1);payment=row.GetString(2);
            method=row.GetString(3);condition=row.GetString(4);quantity=row.GetInt32(5);price=row.GetDecimal(6);}
        if(input.Disposition=="restockable")
        {
            await using var restock=new NpgsqlCommand("""
                UPDATE app.reuse_listing l SET quantity=l.quantity+@qty,
                  status=CASE WHEN l.status='sold' THEN 'active' ELSE l.status END,
                  version=l.version+1,updated_at=now()
                WHERE l.id=@listing AND l.condition=@condition
                  AND l.status IN ('sold','active') AND l.availability='available'
                  AND NOT EXISTS(SELECT 1 FROM app.reuse_reservation r
                    WHERE r.listing_id=l.id AND r.status='active')
                """,db,tx);
            restock.Parameters.AddWithValue("listing",listingId);restock.Parameters.AddWithValue("condition",condition);
            restock.Parameters.AddWithValue("qty",quantity);
            if(await restock.ExecuteNonQueryAsync(ct)!=1)
                return Results.Conflict(new{error="The listing condition or availability changed. Review it before restocking."});
        }
        string? refundState=null;
        if(payment is "offline_recorded" or "sandbox_confirmed")
        {
            refundState=method=="safepay_sandbox"?"pending_provider":"pending_offline";
            await using var refund=new NpgsqlCommand("""
                INSERT INTO app.reuse_refund_resolution(transaction_id,return_request_id,amount_minor,state,method)
                VALUES(@order,@request,@amount,@state,@method)
                """,db,tx);
            refund.Parameters.AddWithValue("order",orderId);refund.Parameters.AddWithValue("request",requestId);
            refund.Parameters.AddWithValue("amount",decimal.ToInt64(price*quantity*100m));
            refund.Parameters.AddWithValue("state",refundState);refund.Parameters.AddWithValue("method",method);
            await refund.ExecuteNonQueryAsync(ct);
        }
        await Event(db,tx,requestId,account.Id.Value,"approved","received",input.AssessmentNote,ct);
        await Notify(db,tx,buyerId,requestId,orderId,"RELAY returned item received",
            refundState is null?"The seller recorded receipt. No collected payment needs a refund.":
              "The seller recorded receipt. A separate refund resolution is pending.","received",ct);
        await tx.CommitAsync(ct);return Results.Ok(new{status="received",refundState,
            restocked=input.Disposition=="restockable"?quantity:0});
    }
    private static async Task<IResult> RecordOffline(Guid orderId,Guid requestId,Offline input,
        ClaimsPrincipal p,ProfileStore profiles,ConflumixDatabase database,CancellationToken ct)
    {
        if(string.IsNullOrWhiteSpace(input.Method)||string.IsNullOrWhiteSpace(input.Reference)||
           input.Method.Trim().Length>80||input.Reference.Trim().Length>120)
            return Results.BadRequest(new{error="Record the actual offline refund method and reference."});
        var account=await Account(p,profiles,database,ct);if(account.Error is not null)return account.Error;
        await using var db=await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx=await db.BeginTransactionAsync(ct);
        await using var cmd=new NpgsqlCommand("""
            UPDATE app.reuse_refund_resolution f SET state='offline_recorded',recorded_by=@seller,
              recorded_at=now(),offline_method=@method,offline_reference=@reference
            FROM app.return_request r,app.reuse_transaction t
            WHERE f.return_request_id=r.id AND r.reuse_transaction_id=t.id
              AND t.id=@order AND r.id=@request AND t.seller_user_id=@seller
              AND r.status='received' AND f.state='pending_offline' RETURNING t.buyer_user_id
            """,db,tx);
        cmd.Parameters.AddWithValue("order",orderId);cmd.Parameters.AddWithValue("request",requestId);
        cmd.Parameters.AddWithValue("seller",account.Id!.Value);cmd.Parameters.AddWithValue("method",input.Method.Trim());
        cmd.Parameters.AddWithValue("reference",input.Reference.Trim());
        if(await cmd.ExecuteScalarAsync(ct) is not Guid buyerId)
            return Results.Conflict(new{error="No unresolved offline refund belongs to this return."});
        await Notify(db,tx,buyerId,requestId,orderId,"RELAY offline refund recorded",
            "The seller recorded an offline refund reference. Check the actual transfer independently.","refund",ct);
        await tx.CommitAsync(ct);
        return Results.Ok(new{state="offline_recorded"});
    }
    private static async Task<IResult> Complete(Guid orderId,Guid requestId,ClaimsPrincipal p,
        ProfileStore profiles,ConflumixDatabase database,CancellationToken ct)
    {
        var account=await Account(p,profiles,database,ct);if(account.Error is not null)return account.Error;
        await using var db=await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx=await db.BeginTransactionAsync(ct);
        await using var cmd=new NpgsqlCommand("""
            UPDATE app.return_request r SET status='completed'
            FROM app.reuse_transaction t WHERE r.id=@request AND r.reuse_transaction_id=t.id
              AND t.id=@order AND t.seller_user_id=@seller AND r.status='received'
              AND NOT EXISTS(SELECT 1 FROM app.reuse_refund_resolution f
                WHERE f.return_request_id=r.id AND f.state IN ('pending_offline','pending_provider'))
            RETURNING t.buyer_user_id
            """,db,tx);
        cmd.Parameters.AddWithValue("order",orderId);cmd.Parameters.AddWithValue("request",requestId);
        cmd.Parameters.AddWithValue("seller",account.Id!.Value);
        if(await cmd.ExecuteScalarAsync(ct) is not Guid buyerId)
            return Results.Conflict(new{error="Receipt or separate refund resolution is still pending."});
        await Event(db,tx,requestId,account.Id.Value,"received","completed",null,ct);
        await Notify(db,tx,buyerId,requestId,orderId,"RELAY return completed",
            "The return is recorded as completed.","completed",ct);
        await tx.CommitAsync(ct);return Results.Ok(new{status="completed"});
    }
    private static async Task Event(NpgsqlConnection db,NpgsqlTransaction tx,Guid requestId,
        Guid actor,string? from,string to,string? note,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand("""
            INSERT INTO app.return_request_event(request_id,actor_user_id,from_status,to_status,note)
            VALUES(@id,@actor,@from,@to,@note)
            """,db,tx);
        cmd.Parameters.AddWithValue("id",requestId);cmd.Parameters.AddWithValue("actor",actor);
        cmd.Parameters.AddWithValue("from",(object?)from??DBNull.Value);cmd.Parameters.AddWithValue("to",to);
        cmd.Parameters.AddWithValue("note",(object?)note??DBNull.Value);await cmd.ExecuteNonQueryAsync(ct);
    }
    private static Task Notify(NpgsqlConnection db,NpgsqlTransaction tx,Guid recipient,
        Guid requestId,Guid orderId,string title,string body,string action,CancellationToken ct)=>
        NotificationEndpoints.Add(db,tx,recipient,"reuse","reuse_return_updated",title,body,
            "return_request",requestId,$"/account/reuse/orders/{orderId}/returns",
            $"reuse-return:{requestId}:{action}:{recipient}",ct);
}
