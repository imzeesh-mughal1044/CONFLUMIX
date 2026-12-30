using System.Security.Claims;
using Npgsql;

namespace Conflumix.Api;

public static class TroveShipmentEndpoints
{
    private sealed record ShipmentChange(string ExpectedStatus,string NextStatus,int Version,
        string? Note,string? CourierName,string? CourierReference,
        DateOnly? RevisedFrom,DateOnly? RevisedTo);
    private static readonly Dictionary<string,string[]> Next=new()
    {
        ["placed"]=["confirmed"],
        ["confirmed"]=["processing"],
        ["processing"]=["dispatched","failed_delivery"],
        ["dispatched"]=["out_for_delivery","failed_delivery"],
        ["out_for_delivery"]=["delivered","failed_delivery"],
        ["failed_delivery"]=["processing"]
    };
    public static IEndpointRouteBuilder MapTroveShipmentEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/trove/orders/{orderId:guid}/tracking",(Guid orderId,ClaimsPrincipal principal,
            ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)=>
            Get(orderId,principal,profiles,db,false,ct)).RequireAuthorization();
        app.MapGet("/api/seller/trove/orders/{orderId:guid}/tracking",(Guid orderId,ClaimsPrincipal principal,
            ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)=>
            Get(orderId,principal,profiles,db,true,ct)).RequireAuthorization();
        app.MapPost("/api/seller/trove/orders/{orderId:guid}/tracking",Change)
            .RequireAuthorization().RequireRateLimiting("seller");
        return app;
    }
    private static async Task<IResult> Get(Guid orderId,ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase db,bool sellerView,CancellationToken ct)
    {
        if(db.DataSource is null)return Results.StatusCode(503);
        Guid scope;
        if(sellerView)
        {
            var seller=await TroveProductEndpoints.ResolveSeller(principal,profiles,db,ct);
            if(seller.Error is not null)return seller.Error;
            scope=seller.Value!.Value.StoreId;
        }
        else
        {
            var profile=await profiles.EnsureAsync(principal,ct);
            if(profile is not {Status:"active"})return Results.Unauthorized();
            scope=profile.AccountId;
        }
        var column=sellerView?"o.store_id":"o.buyer_user_id";
        await using var connection=await db.DataSource.OpenObservedConnectionAsync(ct);
        var privateBeneficiary=!sellerView&&await HavenContributionEndpoints.IsSponsoredOrder(connection,orderId,ct);
        await using var command=new NpgsqlCommand($"""
            SELECT o.reference,o.status,o.payment_state,o.delivery_method_snapshot,
              o.original_delivery_from,o.original_delivery_to,o.address_snapshot,
              s.id,s.tracking_reference,s.status,s.revised_estimate_from,s.revised_estimate_to,
              s.delay_reason,s.courier_name,s.courier_reference,s.dispatched_at,s.delivered_at,s.version,
              o.recipient_name_snapshot,o.contact_email_snapshot,o.contact_phone_snapshot
            FROM app.sales_order o LEFT JOIN app.shipment s ON s.order_id=o.id
            WHERE o.id=@order AND {column}=@scope
            """,connection);
        command.Parameters.AddWithValue("order",orderId);
        command.Parameters.AddWithValue("scope",scope);
        Guid? shipmentId;object order;
        await using(var reader=await command.ExecuteReaderAsync(ct))
        {
            if(!await reader.ReadAsync(ct))return Results.NotFound();
            shipmentId=reader.IsDBNull(7)?null:reader.GetGuid(7);
            order=new{orderId,reference=reader.GetString(0),orderStatus=reader.GetString(1),
                paymentState=reader.GetString(2),method=reader.IsDBNull(3)?null:reader.GetString(3),
                originalFrom=reader.IsDBNull(4)?(DateOnly?)null:reader.GetFieldValue<DateOnly>(4),
                originalTo=reader.IsDBNull(5)?(DateOnly?)null:reader.GetFieldValue<DateOnly>(5),
                destination=privateBeneficiary||reader.IsDBNull(6)?null:System.Text.Json.JsonSerializer.Deserialize<object>(reader.GetString(6)),
                shipmentId,trackingReference=reader.IsDBNull(8)?null:reader.GetString(8),
                status=reader.IsDBNull(9)?null:reader.GetString(9),
                revisedFrom=reader.IsDBNull(10)?(DateOnly?)null:reader.GetFieldValue<DateOnly>(10),
                revisedTo=reader.IsDBNull(11)?(DateOnly?)null:reader.GetFieldValue<DateOnly>(11),
                delayReason=reader.IsDBNull(12)?null:reader.GetString(12),
                courierName=reader.IsDBNull(13)?null:reader.GetString(13),
                courierReference=reader.IsDBNull(14)?null:reader.GetString(14),
                dispatchedAt=reader.IsDBNull(15)?(DateTime?)null:reader.GetDateTime(15),
                deliveredAt=reader.IsDBNull(16)?(DateTime?)null:reader.GetDateTime(16),
                version=reader.IsDBNull(17)?(int?)null:reader.GetInt32(17),
                recipientName=privateBeneficiary?"Beneficiary organization":reader.IsDBNull(18)?null:reader.GetString(18),
                contactEmail=privateBeneficiary||reader.IsDBNull(19)?null:reader.GetString(19),
                contactPhone=privateBeneficiary||reader.IsDBNull(20)?null:reader.GetString(20)};
        }
        var events=new List<object>();
        if(shipmentId is Guid id)
        {
            await using var history=new NpgsqlCommand("""
                SELECT event_type,note,occurred_at,revised_estimate_from,revised_estimate_to
                FROM app.shipment_event WHERE shipment_id=@shipment ORDER BY occurred_at,id
                """,connection);
            history.Parameters.AddWithValue("shipment",id);
            await using var reader=await history.ExecuteReaderAsync(ct);
            while(await reader.ReadAsync(ct))events.Add(new{type=reader.GetString(0),
                note=reader.IsDBNull(1)?null:reader.GetString(1),at=reader.GetDateTime(2),
                revisedFrom=reader.IsDBNull(3)?(DateOnly?)null:reader.GetFieldValue<DateOnly>(3),
                revisedTo=reader.IsDBNull(4)?(DateOnly?)null:reader.GetFieldValue<DateOnly>(4)});
        }
        return Results.Ok(new{shipment=order,events,sellerView});
    }
    private static async Task<IResult> Change(Guid orderId,ShipmentChange input,
        ClaimsPrincipal principal,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var seller=await TroveProductEndpoints.ResolveSeller(principal,profiles,db,ct);
        if(seller.Error is not null)return seller.Error;
        var delay=input.NextStatus=="delay";
        if(input.Version<1||input.Note?.Length>500||input.CourierName?.Length>100||
            input.CourierReference?.Length>120||
            (!delay&&(!Next.TryGetValue(input.ExpectedStatus,out var allowed)||
                !allowed.Contains(input.NextStatus)))||
            (delay&&(input.ExpectedStatus is "delivered" or "cancelled" ||
                string.IsNullOrWhiteSpace(input.Note)||input.RevisedFrom is null||
                input.RevisedTo<input.RevisedFrom)))
            return Results.BadRequest(new{error="Invalid fulfillment update or missing evidence."});
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx=await connection.BeginTransactionAsync(ct);
        await using var update=new NpgsqlCommand("""
            UPDATE app.shipment s SET status=CASE WHEN @delay THEN s.status ELSE @next END,
              revised_estimate_from=CASE WHEN @delay THEN @revised_from ELSE revised_estimate_from END,
              revised_estimate_to=CASE WHEN @delay THEN @revised_to ELSE revised_estimate_to END,
              delay_reason=CASE WHEN @delay THEN @note ELSE delay_reason END,
              courier_name=CASE WHEN @next='dispatched' THEN @courier ELSE courier_name END,
              courier_reference=CASE WHEN @next='dispatched' THEN @courier_ref ELSE courier_reference END,
              dispatched_at=CASE WHEN @next='dispatched' THEN now() ELSE dispatched_at END,
              delivered_at=CASE WHEN @next='delivered' THEN now() ELSE delivered_at END,
              version=s.version+1,updated_at=now()
            FROM app.sales_order o
            WHERE s.order_id=o.id AND o.id=@order AND o.store_id=@store
              AND s.status=@expected AND s.version=@version
              AND o.status<>'cancelled' AND
                ((o.payment_method='cod' AND o.payment_state IN ('not_collected','offline_recorded'))
                OR (o.payment_method='safepay_sandbox' AND o.payment_state='sandbox_confirmed'))
              AND (@next<>'cancelled' OR (o.payment_method='cod' AND s.status IN ('placed','confirmed')))
              AND (@next<>'dispatched' OR s.method<>'courier' OR
                (length(trim(coalesce(@courier,'')))>0 AND length(trim(coalesce(@courier_ref,'')))>0))
            RETURNING s.id,o.buyer_user_id,o.reference
            """,connection,tx);
        update.Parameters.AddWithValue("order",orderId);
        update.Parameters.AddWithValue("store",seller.Value!.Value.StoreId);
        update.Parameters.AddWithValue("expected",input.ExpectedStatus);
        update.Parameters.AddWithValue("version",input.Version);
        update.Parameters.AddWithValue("next",input.NextStatus);
        update.Parameters.AddWithValue("delay",delay);
        update.Parameters.AddWithValue("note",(object?)input.Note?.Trim()??DBNull.Value);
        update.Parameters.AddWithValue("courier",(object?)input.CourierName?.Trim()??DBNull.Value);
        update.Parameters.AddWithValue("courier_ref",(object?)input.CourierReference?.Trim()??DBNull.Value);
        update.Parameters.AddWithValue("revised_from",(object?)input.RevisedFrom??DBNull.Value);
        update.Parameters.AddWithValue("revised_to",(object?)input.RevisedTo??DBNull.Value);
        Guid shipmentId,buyerId;string reference;
        await using(var reader=await update.ExecuteReaderAsync(ct))
        {
            if(!await reader.ReadAsync(ct))
                return Results.Conflict(new{error="Shipment changed or is unavailable. Refresh first."});
            shipmentId=reader.GetGuid(0);buyerId=reader.GetGuid(1);reference=reader.GetString(2);
        }
        await using(var history=new NpgsqlCommand("""
            INSERT INTO app.shipment_event(shipment_id,event_type,actor_user_id,note,
              revised_estimate_from,revised_estimate_to)
            VALUES (@shipment,@type,@actor,@note,@from,@to)
            """,connection,tx))
        {
            history.Parameters.AddWithValue("shipment",shipmentId);
            history.Parameters.AddWithValue("type",delay?"delay":input.NextStatus);
            history.Parameters.AddWithValue("actor",seller.Value.Value.UserId);
            history.Parameters.AddWithValue("note",(object?)input.Note?.Trim()??DBNull.Value);
            history.Parameters.AddWithValue("from",(object?)input.RevisedFrom??DBNull.Value);
            history.Parameters.AddWithValue("to",(object?)input.RevisedTo??DBNull.Value);
            await history.ExecuteNonQueryAsync(ct);
        }
        if(!delay && input.ExpectedStatus!="failed_delivery" &&
            input.NextStatus is "confirmed" or "processing" or "delivered")
        {
            var nextOrder=input.NextStatus=="delivered"?"completed":input.NextStatus;
            var previousOrder=input.NextStatus=="confirmed"?"pending":input.NextStatus=="processing"?"confirmed":"processing";
            await using var order=new NpgsqlCommand("""
                WITH changed AS (
                  UPDATE app.sales_order SET status=@status,version=version+1,updated_at=now(),
                    completed_at=CASE WHEN @status='completed' THEN now() ELSE completed_at END
                  WHERE id=@id AND status=@previous RETURNING id
                )
                INSERT INTO app.sales_order_status_history
                  (order_id,from_status,to_status,actor_user_id,actor_role,note)
                SELECT id,@previous,@status,@actor,'seller',@note FROM changed
                """,connection,tx);
            order.Parameters.AddWithValue("status",nextOrder);
            order.Parameters.AddWithValue("id",orderId);
            order.Parameters.AddWithValue("previous",previousOrder);
            order.Parameters.AddWithValue("actor",seller.Value.Value.UserId);
            order.Parameters.AddWithValue("note",(object?)input.Note?.Trim()??DBNull.Value);
            if(await order.ExecuteNonQueryAsync(ct)!=1)
                return Results.Conflict(new{error="The order status changed. Refresh before updating shipment."});
        }
        await NotificationEndpoints.Add(connection,tx,buyerId,"trove",
            delay?"trove_delivery_delayed":input.NextStatus=="failed_delivery"?"trove_delivery_failed":
            input.NextStatus=="delivered"?"trove_delivery_completed":"trove_order_updated",
            delay?"TROVE delivery estimate revised":$"TROVE order {input.NextStatus.Replace('_',' ')}",
            $"The seller recorded a {input.NextStatus.Replace('_',' ')} update for {reference}.",
            "trove_order",orderId,$"/new-products/checkout/result?orderId={orderId}",
            $"order:{orderId}:shipment:{input.Version+1}",ct);
        await tx.CommitAsync(ct);
        return Results.Ok(new{status=delay?input.ExpectedStatus:input.NextStatus,version=input.Version+1});
    }
}
