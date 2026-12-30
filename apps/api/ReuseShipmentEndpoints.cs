using System.Security.Claims;
using Npgsql;

namespace Conflumix.Api;

public static class ReuseShipmentEndpoints
{
    private sealed record Change(string ExpectedStatus,string NextStatus,int Version,
        string? Note,string? CourierName,string? CourierReference,
        DateOnly? RevisedFrom,DateOnly? RevisedTo);
    private static readonly Dictionary<string,string[]> Next=new()
    {
        ["placed"]=["confirmed"], ["confirmed"]=["processing"],
        ["processing"]=["dispatched","failed_delivery"],
        ["dispatched"]=["out_for_delivery","failed_delivery"],
        ["out_for_delivery"]=["delivered","failed_delivery"],
        ["failed_delivery"]=["processing"]
    };
    public static IEndpointRouteBuilder MapReuseShipmentEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/reuse/orders/{orderId:guid}/tracking",
            (Guid orderId,ClaimsPrincipal p,ProfileStore s,ConflumixDatabase d,CancellationToken ct)=>
                Get(orderId,p,s,d,false,ct)).RequireAuthorization();
        app.MapGet("/api/seller/reuse/orders/{orderId:guid}/tracking",
            (Guid orderId,ClaimsPrincipal p,ProfileStore s,ConflumixDatabase d,CancellationToken ct)=>
                Get(orderId,p,s,d,true,ct)).RequireAuthorization();
        app.MapPost("/api/seller/reuse/orders/{orderId:guid}/tracking",ChangeStatus)
            .RequireAuthorization().RequireRateLimiting("seller");
        return app;
    }
    private static async Task<IResult> Get(Guid orderId,ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase database,bool seller,CancellationToken ct)
    {
        if(database.DataSource is null)return Results.StatusCode(503);
        var profile=await profiles.EnsureAsync(principal,ct);
        if(profile is not {Status:"active"})return Results.Unauthorized();
        var scope=seller?"t.seller_user_id":"t.buyer_user_id";
        await using var db=await database.DataSource.OpenObservedConnectionAsync(ct);
        await using var cmd=new NpgsqlCommand($"""
            SELECT t.reference,t.status,t.payment_state,t.delivery_method,
              COALESCE(s.original_estimate_from,t.original_delivery_from),
              COALESCE(s.original_estimate_to,t.original_delivery_to),t.address_snapshot::text,
              s.id,s.tracking_reference,s.status,s.revised_estimate_from,s.revised_estimate_to,
              s.delay_reason,s.courier_name,s.courier_reference,s.dispatched_at,s.delivered_at,s.version,
              t.recipient_name_snapshot,t.contact_email_snapshot,t.contact_phone_snapshot
            FROM app.reuse_transaction t LEFT JOIN app.shipment s ON s.reuse_transaction_id=t.id
            WHERE t.id=@order AND {scope}=@actor
            """,db);
        cmd.Parameters.AddWithValue("order",orderId);cmd.Parameters.AddWithValue("actor",profile.AccountId);
        Guid? shipmentId;object shipment;
        await using(var row=await cmd.ExecuteReaderAsync(ct))
        {
            if(!await row.ReadAsync(ct))return Results.NotFound();
            shipmentId=row.IsDBNull(7)?null:row.GetGuid(7);
            shipment=new{orderId,reference=row.GetString(0),orderStatus=row.GetString(1),
                paymentState=row.GetString(2),method=row.IsDBNull(3)?null:row.GetString(3),
                originalFrom=row.IsDBNull(4)?(DateOnly?)null:row.GetFieldValue<DateOnly>(4),
                originalTo=row.IsDBNull(5)?(DateOnly?)null:row.GetFieldValue<DateOnly>(5),
                destination=seller&&!row.IsDBNull(6)?System.Text.Json.JsonSerializer.Deserialize<object>(row.GetString(6)):null,
                shipmentId,trackingReference=row.IsDBNull(8)?null:row.GetString(8),
                status=row.IsDBNull(9)?null:row.GetString(9),
                revisedFrom=row.IsDBNull(10)?(DateOnly?)null:row.GetFieldValue<DateOnly>(10),
                revisedTo=row.IsDBNull(11)?(DateOnly?)null:row.GetFieldValue<DateOnly>(11),
                delayReason=row.IsDBNull(12)?null:row.GetString(12),
                courierName=row.IsDBNull(13)?null:row.GetString(13),
                courierReference=row.IsDBNull(14)?null:row.GetString(14),
                dispatchedAt=row.IsDBNull(15)?(DateTime?)null:row.GetDateTime(15),
                deliveredAt=row.IsDBNull(16)?(DateTime?)null:row.GetDateTime(16),
                version=row.IsDBNull(17)?(int?)null:row.GetInt32(17),
                recipientName=seller&&!row.IsDBNull(18)?row.GetString(18):null,
                contactEmail=seller&&!row.IsDBNull(19)?row.GetString(19):null,
                contactPhone=seller&&!row.IsDBNull(20)?row.GetString(20):null};
        }
        var events=new List<object>();
        if(shipmentId is Guid id)
        {
            await using var cmd2=new NpgsqlCommand("""
                SELECT event_type,note,occurred_at,revised_estimate_from,revised_estimate_to
                FROM app.shipment_event WHERE shipment_id=@id ORDER BY occurred_at,id
                """,db);
            cmd2.Parameters.AddWithValue("id",id);
            await using var rows=await cmd2.ExecuteReaderAsync(ct);
            while(await rows.ReadAsync(ct))events.Add(new{type=rows.GetString(0),
                note=rows.IsDBNull(1)?null:rows.GetString(1),at=rows.GetDateTime(2),
                revisedFrom=rows.IsDBNull(3)?(DateOnly?)null:rows.GetFieldValue<DateOnly>(3),
                revisedTo=rows.IsDBNull(4)?(DateOnly?)null:rows.GetFieldValue<DateOnly>(4)});
        }
        return Results.Ok(new{shipment,events,sellerView=seller});
    }
    private static async Task<IResult> ChangeStatus(Guid orderId,Change input,
        ClaimsPrincipal principal,ProfileStore profiles,ConflumixDatabase database,CancellationToken ct)
    {
        if(database.DataSource is null)return Results.StatusCode(503);
        var profile=await profiles.EnsureAsync(principal,ct);
        if(profile is not {Status:"active"})return Results.Unauthorized();
        var delay=input.NextStatus=="delay";
        if(input.Version<1||input.Note?.Length>500||input.CourierName?.Length>100||
            input.CourierReference?.Length>120||
            (!delay&&(!Next.TryGetValue(input.ExpectedStatus,out var allowed)||!allowed.Contains(input.NextStatus)))||
            (delay&&(input.ExpectedStatus is "delivered" or "cancelled" ||
                string.IsNullOrWhiteSpace(input.Note)||input.RevisedFrom is null||
                input.RevisedTo is null||input.RevisedFrom<DateOnly.FromDateTime(DateTime.UtcNow)||
                input.RevisedTo<input.RevisedFrom))||
            (input.NextStatus=="dispatched"&&string.IsNullOrWhiteSpace(input.Note)))
            return Results.BadRequest(new{error="Enter a valid next status, version and delivery details."});
        await using var db=await database.DataSource.OpenObservedConnectionAsync(ct);
        await using var tx=await db.BeginTransactionAsync(ct);
        await using var cmd=new NpgsqlCommand("""
            UPDATE app.shipment s SET status=CASE WHEN @delay THEN s.status ELSE @next END,
              revised_estimate_from=CASE WHEN @delay THEN @revised_from ELSE revised_estimate_from END,
              revised_estimate_to=CASE WHEN @delay THEN @revised_to ELSE revised_estimate_to END,
              delay_reason=CASE WHEN @delay THEN @note ELSE delay_reason END,
              courier_name=CASE WHEN @next='dispatched' THEN @courier ELSE courier_name END,
              courier_reference=CASE WHEN @next='dispatched' THEN @courier_ref ELSE courier_reference END,
              dispatched_at=CASE WHEN @next='dispatched' THEN now() ELSE dispatched_at END,
              delivered_at=CASE WHEN @next='delivered' THEN now() ELSE delivered_at END,
              version=s.version+1,updated_at=now()
            FROM app.reuse_transaction t
            WHERE s.reuse_transaction_id=t.id AND t.id=@order AND t.seller_user_id=@seller
              AND s.status=@expected AND s.version=@version AND t.status='purchased'
              AND ((t.payment_method='cod' AND t.payment_state='not_collected') OR
                   (t.payment_method='safepay_sandbox' AND t.payment_state='sandbox_confirmed'))
              AND (@next<>'dispatched' OR s.method<>'courier' OR
                (length(trim(coalesce(@courier,'')))>0 AND length(trim(coalesce(@courier_ref,'')))>0))
            RETURNING s.id,t.buyer_user_id,t.reference
            """,db,tx);
        cmd.Parameters.AddWithValue("order",orderId);cmd.Parameters.AddWithValue("seller",profile.AccountId);
        cmd.Parameters.AddWithValue("expected",input.ExpectedStatus);cmd.Parameters.AddWithValue("version",input.Version);
        cmd.Parameters.AddWithValue("next",input.NextStatus);cmd.Parameters.AddWithValue("delay",delay);
        cmd.Parameters.AddWithValue("note",(object?)input.Note?.Trim()??DBNull.Value);
        cmd.Parameters.AddWithValue("courier",(object?)input.CourierName?.Trim()??DBNull.Value);
        cmd.Parameters.AddWithValue("courier_ref",(object?)input.CourierReference?.Trim()??DBNull.Value);
        cmd.Parameters.AddWithValue("revised_from",(object?)input.RevisedFrom??DBNull.Value);
        cmd.Parameters.AddWithValue("revised_to",(object?)input.RevisedTo??DBNull.Value);
        Guid shipmentId,buyerId;string reference;
        await using(var row=await cmd.ExecuteReaderAsync(ct))
        {if(!await row.ReadAsync(ct))return Results.Conflict(new{error="Shipment changed or is unavailable."});
            shipmentId=row.GetGuid(0);buyerId=row.GetGuid(1);reference=row.GetString(2);}
        await using(var history=new NpgsqlCommand("""
            INSERT INTO app.shipment_event(shipment_id,event_type,actor_user_id,note,
              revised_estimate_from,revised_estimate_to)
            VALUES(@id,@type,@actor,@note,@from,@to)
            """,db,tx))
        {history.Parameters.AddWithValue("id",shipmentId);history.Parameters.AddWithValue("type",delay?"delay":input.NextStatus);
            history.Parameters.AddWithValue("actor",profile.AccountId);
            history.Parameters.AddWithValue("note",(object?)input.Note?.Trim()??DBNull.Value);
            history.Parameters.AddWithValue("from",(object?)input.RevisedFrom??DBNull.Value);
            history.Parameters.AddWithValue("to",(object?)input.RevisedTo??DBNull.Value);
            await history.ExecuteNonQueryAsync(ct);}
        if(!delay&&input.NextStatus=="delivered")
        {
            await using var complete=new NpgsqlCommand("""
                UPDATE app.reuse_transaction SET status='completed',completed_at=now(),
                  updated_at=now(),version=version+1 WHERE id=@order AND status='purchased';
                INSERT INTO app.reuse_transaction_event(transaction_id,from_status,to_status,
                  actor_user_id,note) VALUES(@order,'purchased','completed',@actor,'Delivery confirmed');
                """,db,tx);
            complete.Parameters.AddWithValue("order",orderId);complete.Parameters.AddWithValue("actor",profile.AccountId);
            await complete.ExecuteNonQueryAsync(ct);
        }
        await NotificationEndpoints.Add(db,tx,buyerId,"reuse","reuse_order_status",
            delay?"RELAY delivery estimate revised":$"RELAY order {input.NextStatus.Replace('_',' ')}",
            $"The seller recorded a {input.NextStatus.Replace('_',' ')} update for {reference}.",
            "reuse_transaction",orderId,$"/account/reuse/orders/{orderId}/tracking",
            $"reuse-order:{orderId}:shipment:{input.Version+1}",ct);
        await tx.CommitAsync(ct);
        return Results.Ok(new{status=delay?input.ExpectedStatus:input.NextStatus,version=input.Version+1});
    }
}
