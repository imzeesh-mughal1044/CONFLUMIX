using System.Security.Claims;
using Npgsql;

namespace Conflumix.Api;

public static class ReuseHandoverEndpoints
{
    private sealed record Proposal(int Version,string Window,string LocationGuidance);
    private sealed record Versioned(int Version);
    private sealed record Inspection(int Version,string Outcome,string? Reason);
    private sealed record State(Guid Buyer,Guid Seller,Guid Listing,string OrderStatus,string PaymentState,
        string HandoverStatus,int Version,DateTime? BuyerConfirmed,DateTime? SellerConfirmed,
        string InspectionStatus,string? InspectionOutcome,int Quantity);
    public static IEndpointRouteBuilder MapReuseHandoverEndpoints(this IEndpointRouteBuilder app)
    {
        var buyer=app.MapGroup("/api/reuse/orders/{id:guid}/handover")
            .RequireAuthorization().RequireRateLimiting("seller");
        buyer.MapGet("",Get);buyer.MapPost("/confirm-time",ConfirmTime);
        buyer.MapPost("/inspection",Inspect);buyer.MapPost("/confirm",Confirm);
        var seller=app.MapGroup("/api/seller/reuse/orders/{id:guid}/handover")
            .RequireAuthorization().RequireRateLimiting("seller");
        seller.MapGet("",Get);seller.MapPost("/propose",Propose);seller.MapPost("/confirm",Confirm);
        return app;
    }
    private static async Task<(Guid? Id,IResult? Error)> Account(ClaimsPrincipal p,ProfileStore profiles,
        ConflumixDatabase database,CancellationToken ct)
    {if(database.DataSource is null)return(null,Results.StatusCode(503));
        var user=await profiles.EnsureAsync(p,ct);
        return user is {Status:"active"}?(user.AccountId,null):(null,Results.Unauthorized());}
    private static async Task<State?> Load(NpgsqlConnection db,NpgsqlTransaction? tx,Guid id,Guid actor,
        bool locked,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand($"""
            SELECT t.buyer_user_id,t.seller_user_id,t.listing_id,t.status,t.payment_state,
              h.status,h.version,h.buyer_confirmed_at,h.seller_confirmed_at,
              i.status,i.outcome,t.quantity
            FROM app.reuse_transaction t JOIN app.reuse_handover h ON h.transaction_id=t.id
            JOIN app.reuse_inspection i ON i.transaction_id=t.id
            WHERE t.id=@id AND (t.buyer_user_id=@actor OR t.seller_user_id=@actor)
              AND t.delivery_method='local_collection'
            {(locked?"FOR UPDATE OF t,h,i":"")}
            """,db,tx);
        cmd.Parameters.AddWithValue("id",id);cmd.Parameters.AddWithValue("actor",actor);
        await using var r=await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct)?new State(r.GetGuid(0),r.GetGuid(1),r.GetGuid(2),
            r.GetString(3),r.GetString(4),r.GetString(5),r.GetInt32(6),
            r.IsDBNull(7)?null:r.GetDateTime(7),r.IsDBNull(8)?null:r.GetDateTime(8),
            r.GetString(9),r.IsDBNull(10)?null:r.GetString(10),r.GetInt32(11)):null;
    }
    private static async Task<IResult> Get(Guid id,ClaimsPrincipal p,ProfileStore profiles,
        ConflumixDatabase database,CancellationToken ct)
    {
        var account=await Account(p,profiles,database,ct);if(account.Error is not null)return account.Error;
        await using var db=await database.DataSource!.OpenObservedConnectionAsync(ct);
        var state=await Load(db,null,id,account.Id!.Value,false,ct);
        if(state is null)return Results.NotFound();
        await using var cmd=new NpgsqlCommand("""
            SELECT h.scheduled_window,h.location_guidance,h.proposed_at,h.buyer_accepted_at,
              h.completed_at,h.issue_summary,i.completed_at,i.buyer_reason
            FROM app.reuse_handover h JOIN app.reuse_inspection i ON i.transaction_id=h.transaction_id
            WHERE h.transaction_id=@id
            """,db);cmd.Parameters.AddWithValue("id",id);
        await using var row=await cmd.ExecuteReaderAsync(ct);await row.ReadAsync(ct);
        return Results.Ok(new{role=account.Id==state.Buyer?"buyer":"seller",
            orderStatus=state.OrderStatus,paymentState=state.PaymentState,
            status=state.HandoverStatus,version=state.Version,
            window=row.IsDBNull(0)?null:row.GetString(0),
            locationGuidance=row.IsDBNull(1)?null:row.GetString(1),
            proposedAt=row.IsDBNull(2)?(DateTime?)null:row.GetDateTime(2),
            buyerAcceptedAt=row.IsDBNull(3)?(DateTime?)null:row.GetDateTime(3),
            completedAt=row.IsDBNull(4)?(DateTime?)null:row.GetDateTime(4),
            issue=row.IsDBNull(5)?null:row.GetString(5),
            inspectionStatus=state.InspectionStatus,inspectionOutcome=state.InspectionOutcome,
            inspectionCompletedAt=row.IsDBNull(6)?(DateTime?)null:row.GetDateTime(6),
            inspectionReason=row.IsDBNull(7)?null:row.GetString(7),
            buyerConfirmed=state.BuyerConfirmed,sellerConfirmed=state.SellerConfirmed});
    }
    private static async Task<IResult> Propose(Guid id,Proposal input,ClaimsPrincipal p,
        ProfileStore profiles,ConflumixDatabase database,CancellationToken ct)
    {
        if(input.Version<1||string.IsNullOrWhiteSpace(input.Window)||
            string.IsNullOrWhiteSpace(input.LocationGuidance)||
            input.Window.Trim().Length is < 10 or > 200||
            input.LocationGuidance.Trim().Length is < 5 or > 500)
            return Results.BadRequest(new{error="Provide a time window and suitable meeting guidance."});
        var account=await Account(p,profiles,database,ct);if(account.Error is not null)return account.Error;
        await using var db=await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx=await db.BeginTransactionAsync(ct);
        var state=await Load(db,tx,id,account.Id!.Value,true,ct);
        if(state is null)return Results.NotFound();if(state.Seller!=account.Id)return Results.Forbid();
        if(state.Version!=input.Version||state.OrderStatus!="purchased"||
           state.PaymentState!="not_collected"||state.HandoverStatus is not ("pending_scheduling" or "time_proposed"))
            return Results.Conflict(new{error="Handover changed or cannot be scheduled."});
        await using var cmd=new NpgsqlCommand("""
            UPDATE app.reuse_handover SET scheduled_window=@window,location_guidance=@location,
              status='time_proposed',proposed_at=now(),buyer_accepted_at=NULL,
              version=version+1,updated_at=now() WHERE transaction_id=@id AND version=@version
            """,db,tx);
        cmd.Parameters.AddWithValue("id",id);cmd.Parameters.AddWithValue("version",input.Version);
        cmd.Parameters.AddWithValue("window",input.Window.Trim());cmd.Parameters.AddWithValue("location",input.LocationGuidance.Trim());
        if(await cmd.ExecuteNonQueryAsync(ct)!=1)return Results.Conflict(new{error="Handover changed."});
        await Notify(db,tx,state.Buyer,id,"RELAY meeting proposed","Review the proposed collection time and public meeting guidance.","time-proposed",ct);
        await tx.CommitAsync(ct);return Results.Ok(new{status="time_proposed",version=input.Version+1});
    }
    private static async Task<IResult> ConfirmTime(Guid id,Versioned input,ClaimsPrincipal p,
        ProfileStore profiles,ConflumixDatabase database,CancellationToken ct)
    {
        var account=await Account(p,profiles,database,ct);if(account.Error is not null)return account.Error;
        await using var db=await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx=await db.BeginTransactionAsync(ct);
        var state=await Load(db,tx,id,account.Id!.Value,true,ct);
        if(state is null)return Results.NotFound();if(state.Buyer!=account.Id)return Results.Forbid();
        if(state.Version!=input.Version||state.OrderStatus!="purchased"||
           state.PaymentState!="not_collected"||state.HandoverStatus!="time_proposed")
            return Results.Conflict(new{error="Meeting proposal changed."});
        await using var cmd=new NpgsqlCommand("""
            UPDATE app.reuse_handover SET status='time_confirmed',buyer_accepted_at=now(),
              version=version+1,updated_at=now() WHERE transaction_id=@id AND version=@version
            """,db,tx);
        cmd.Parameters.AddWithValue("id",id);cmd.Parameters.AddWithValue("version",input.Version);
        if(await cmd.ExecuteNonQueryAsync(ct)!=1)return Results.Conflict(new{error="Meeting proposal changed."});
        await Notify(db,tx,state.Seller,id,"RELAY meeting confirmed","The buyer confirmed the proposed collection arrangement.","time-confirmed",ct);
        await tx.CommitAsync(ct);return Results.Ok(new{status="time_confirmed",version=input.Version+1});
    }
    private static async Task<IResult> Inspect(Guid id,Inspection input,ClaimsPrincipal p,
        ProfileStore profiles,ConflumixDatabase database,CancellationToken ct)
    {
        if(input.Outcome is not ("accepted" or "rejected")||
           (input.Outcome=="rejected"&&(string.IsNullOrWhiteSpace(input.Reason)||
               input.Reason.Trim().Length is < 5 or > 1000)))
            return Results.BadRequest(new{error="Provide a valid inspection decision and rejection reason."});
        var account=await Account(p,profiles,database,ct);if(account.Error is not null)return account.Error;
        await using var db=await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx=await db.BeginTransactionAsync(ct);
        var state=await Load(db,tx,id,account.Id!.Value,true,ct);
        if(state is null)return Results.NotFound();if(state.Buyer!=account.Id)return Results.Forbid();
        if(state.Version!=input.Version||state.OrderStatus!="purchased"||
           state.PaymentState!="not_collected"||state.HandoverStatus!="time_confirmed"||
           state.InspectionStatus!="pending")
            return Results.Conflict(new{error="This inspection cannot be recorded now."});
        await using(var cmd=new NpgsqlCommand("""
            UPDATE app.reuse_inspection SET status='completed',outcome=@outcome,buyer_reason=@reason,
              completed_at=now(),updated_at=now() WHERE transaction_id=@id AND status='pending';
            UPDATE app.reuse_handover SET status=@handover,issue_summary=@reason,
              version=version+1,updated_at=now() WHERE transaction_id=@id AND version=@version;
            """,db,tx))
        {cmd.Parameters.AddWithValue("id",id);cmd.Parameters.AddWithValue("version",input.Version);
            cmd.Parameters.AddWithValue("outcome",input.Outcome);
            cmd.Parameters.AddWithValue("handover",input.Outcome=="accepted"?"awaiting_confirmation":"issue_reported");
            cmd.Parameters.AddWithValue("reason",(object?)input.Reason?.Trim()??DBNull.Value);
            await cmd.ExecuteNonQueryAsync(ct);}
        if(input.Outcome=="rejected")
        {
            await using(var cmd=new NpgsqlCommand("""
                UPDATE app.reuse_transaction SET status='cancelled',payment_state='voided',
                  cancelled_by=@buyer,cancellation_reason=@reason,inventory_restored_at=now(),
                  version=version+1,updated_at=now() WHERE id=@id AND status='purchased'
                  AND inventory_restored_at IS NULL;
                UPDATE app.payment SET state='voided',updated_at=now()
                  WHERE mode='reuse' AND subject_type='reuse_transaction' AND subject_id=@id
                    AND state='not_collected';
                UPDATE app.reuse_listing SET quantity=quantity+@qty,
                  status=CASE WHEN status IN ('sold','reserved') AND NOT EXISTS(
                    SELECT 1 FROM app.reuse_reservation r WHERE r.listing_id=@listing AND r.status='active')
                    THEN 'active' ELSE status END,version=version+1,updated_at=now()
                  WHERE id=@listing;
                INSERT INTO app.reuse_transaction_event(transaction_id,from_status,to_status,
                  actor_user_id,note) VALUES(@id,'purchased','cancelled',@buyer,@reason);
                """,db,tx))
            {cmd.Parameters.AddWithValue("id",id);cmd.Parameters.AddWithValue("buyer",account.Id.Value);
                cmd.Parameters.AddWithValue("reason",input.Reason!.Trim());cmd.Parameters.AddWithValue("qty",state.Quantity);
                cmd.Parameters.AddWithValue("listing",state.Listing);await cmd.ExecuteNonQueryAsync(ct);}
        }
        await Notify(db,tx,state.Seller,id,input.Outcome=="accepted"?"RELAY inspection accepted":"RELAY inspection rejected",
            input.Outcome=="accepted"?"The buyer accepted the item's condition. Confirm handover after transfer.":
              "The buyer rejected the item at inspection; this unpaid order was cancelled.",
            input.Outcome=="accepted"?"inspection-accepted":"inspection-rejected",ct);
        await tx.CommitAsync(ct);return Results.Ok(new{outcome=input.Outcome,
            status=input.Outcome=="accepted"?"awaiting_confirmation":"issue_reported",version=input.Version+1});
    }
    private static async Task<IResult> Confirm(Guid id,Versioned input,ClaimsPrincipal p,
        ProfileStore profiles,ConflumixDatabase database,CancellationToken ct)
    {
        var account=await Account(p,profiles,database,ct);if(account.Error is not null)return account.Error;
        await using var db=await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx=await db.BeginTransactionAsync(ct);
        var state=await Load(db,tx,id,account.Id!.Value,true,ct);
        if(state is null)return Results.NotFound();
        if(state.Version!=input.Version||state.OrderStatus!="purchased"||
           state.PaymentState!="not_collected"||state.HandoverStatus!="awaiting_confirmation"||
           state.InspectionOutcome!="accepted")
            return Results.Conflict(new{error="Handover is not ready for confirmation."});
        var buyer=state.Buyer==account.Id.Value;
        if((buyer?state.BuyerConfirmed:state.SellerConfirmed) is not null)
            return Results.Conflict(new{error="You already confirmed the transfer."});
        var finished=(buyer?state.SellerConfirmed:state.BuyerConfirmed) is not null;
        await using(var cmd=new NpgsqlCommand($"""
            UPDATE app.reuse_handover SET {(buyer?"buyer_confirmed_at":"seller_confirmed_at")}=now(),
              status=CASE WHEN @finished THEN 'completed' ELSE status END,
              completed_at=CASE WHEN @finished THEN now() ELSE completed_at END,
              version=version+1,updated_at=now()
            WHERE transaction_id=@id AND version=@version
            """,db,tx))
        {cmd.Parameters.AddWithValue("id",id);cmd.Parameters.AddWithValue("version",input.Version);
            cmd.Parameters.AddWithValue("finished",finished);
            if(await cmd.ExecuteNonQueryAsync(ct)!=1)return Results.Conflict(new{error="Handover changed."});}
        if(finished)
        {
            await using var cmd=new NpgsqlCommand("""
                UPDATE app.reuse_transaction SET status='completed',completed_at=now(),
                  version=version+1,updated_at=now() WHERE id=@id AND status='purchased';
                INSERT INTO app.reuse_transaction_event(transaction_id,from_status,to_status,
                  actor_user_id,note) VALUES(@id,'purchased','completed',@actor,
                  'Both participants confirmed inspected handover');
                """,db,tx);
            cmd.Parameters.AddWithValue("id",id);cmd.Parameters.AddWithValue("actor",account.Id.Value);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        await Notify(db,tx,buyer?state.Seller:state.Buyer,id,
            finished?"RELAY handover completed":"RELAY handover confirmation",
            finished?"Both participants confirmed transfer. The order is complete.":
              "The other participant confirmed transfer. Please review and confirm your side.",
            $"handover-confirm:{input.Version+1}",ct);
        await tx.CommitAsync(ct);return Results.Ok(new{status=finished?"completed":"awaiting_confirmation",
            version=input.Version+1});
    }
    private static Task Notify(NpgsqlConnection db,NpgsqlTransaction tx,Guid recipient,Guid orderId,
        string title,string body,string suffix,CancellationToken ct)=>
        NotificationEndpoints.Add(db,tx,recipient,"reuse","reuse_handover_updated",title,body,
            "reuse_transaction",orderId,$"/account/reuse/orders/{orderId}/handover",
            $"reuse-handover:{orderId}:{suffix}:{recipient}",ct);
}
