using System.Security.Claims;
using Npgsql;

namespace Conflumix.Api;

public static class TroveOrderOperationsEndpoints
{
    private sealed record CancelInput(string? Reason);
    private sealed record OfflineRefundInput(string? Method,string? Reference);

    public static IEndpointRouteBuilder MapTroveOrderOperationsEndpoints(this IEndpointRouteBuilder app)
    {
        var buyer=app.MapGroup("/api/trove/orders").RequireAuthorization().RequireRateLimiting("seller-review");
        buyer.MapPost("/{orderId:guid}/cancel",CancelBuyer);
        var seller=app.MapGroup("/api/seller/trove/orders").RequireAuthorization().RequireRateLimiting("seller-review");
        seller.MapPost("/{orderId:guid}/cancel",CancelSeller);
        seller.MapPost("/{orderId:guid}/archive",Archive);
        seller.MapPost("/{orderId:guid}/restore",Restore);
        seller.MapGet("/section-counts",SectionCounts);
        seller.MapPost("/{orderId:guid}/refunds/{refundId:guid}/record-offline",RecordOfflineRefund);
        return app;
    }

    private static async Task<IResult> CancelBuyer(Guid orderId,CancelInput input,ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        if(db.DataSource is null)return Results.StatusCode(503);
        var profile=await profiles.EnsureAsync(principal,ct);
        if(profile is not {Status:"active"})return Results.Unauthorized();
        return await Cancel(orderId,input,profile.AccountId,"buyer",null,db,ct);
    }
    private static async Task<IResult> CancelSeller(Guid orderId,CancelInput input,ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var seller=await TroveProductEndpoints.ResolveSeller(principal,profiles,db,ct);
        if(seller.Error is not null)return seller.Error;
        return await Cancel(orderId,input,seller.Value!.Value.UserId,"seller",seller.Value.Value.StoreId,db,ct);
    }
    private static async Task<IResult> Cancel(Guid orderId,CancelInput input,Guid actor,string role,Guid? storeId,
        ConflumixDatabase db,CancellationToken ct)
    {
        var reason=input.Reason?.Trim();
        if(string.IsNullOrWhiteSpace(reason)||reason.Length>500)
            return Results.BadRequest(new{error="Enter a cancellation reason of at most 500 characters."});
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx=await connection.BeginTransactionAsync(ct);
        string before,paymentMethod,paymentState;Guid buyerId,sellerId;decimal amount;
        await using(var read=new NpgsqlCommand("""
            SELECT o.status,o.payment_method,o.payment_state,o.buyer_user_id,sp.user_id,o.total
            FROM app.sales_order o JOIN app.seller_profile sp ON sp.id=o.seller_profile_id
            WHERE o.id=@order AND ((@role='buyer' AND o.buyer_user_id=@actor)
                OR (@role='seller' AND o.store_id=@store AND sp.user_id=@actor))
            FOR UPDATE OF o
            """,connection,tx))
        {
            read.Parameters.AddWithValue("order",orderId);read.Parameters.AddWithValue("role",role);
            read.Parameters.AddWithValue("actor",actor);
            read.Parameters.Add("store",NpgsqlTypes.NpgsqlDbType.Uuid).Value=(object?)storeId??DBNull.Value;
            await using var row=await read.ExecuteReaderAsync(ct);
            if(!await row.ReadAsync(ct))return Results.NotFound();
            before=row.GetString(0);paymentMethod=row.GetString(1);paymentState=row.GetString(2);
            buyerId=row.GetGuid(3);sellerId=row.GetGuid(4);amount=row.GetDecimal(5);
        }
        if(before is not ("pending" or "confirmed" or "processing") ||
           (paymentMethod=="cod" ? paymentState!="not_collected" : paymentState!="sandbox_confirmed"))
            return Results.Conflict(new{error="This order cannot be cancelled in its current fulfillment or payment state."});
        await using(var guard=new NpgsqlCommand("""
            SELECT status FROM app.shipment WHERE order_id=@order FOR UPDATE
            """,connection,tx))
        {
            guard.Parameters.AddWithValue("order",orderId);
            var status=await guard.ExecuteScalarAsync(ct) as string;
            if(status is not null && status is not ("placed" or "confirmed" or "processing"))
                return Results.Conflict(new{error="The shipment has moved beyond the cancellation stage."});
        }
        await using(var update=new NpgsqlCommand("""
            UPDATE app.sales_order SET status='cancelled',inventory_restored_at=now(),
                version=version+1,updated_at=now()
            WHERE id=@order AND inventory_restored_at IS NULL
            """,connection,tx))
        {
            update.Parameters.AddWithValue("order",orderId);
            if(await update.ExecuteNonQueryAsync(ct)!=1)return Results.Conflict(new{error="This order was already cancelled or reconciled."});
        }
        var lines=new List<(Guid? Listing,Guid? Variant,int Quantity)>();
        await using(var read=new NpgsqlCommand("""
            SELECT listing_id,variant_id,quantity FROM app.sales_order_item WHERE order_id=@order
            ORDER BY listing_id,variant_id
            """,connection,tx))
        {
            read.Parameters.AddWithValue("order",orderId);
            await using var rows=await read.ExecuteReaderAsync(ct);
            while(await rows.ReadAsync(ct))lines.Add((rows.IsDBNull(0)?null:rows.GetGuid(0),
                rows.IsDBNull(1)?null:rows.GetGuid(1),rows.GetInt32(2)));
        }
        foreach(var line in lines)
        {
            if(line.Listing is null)continue;
            var table=line.Variant is null?"app.product_listing":"app.listing_variant";
            var versionChange=line.Variant is null?"status=case when status='sold_out' then 'published' else status end,version=version+1,":"";
            await using var restore=new NpgsqlCommand($"""
                UPDATE {table} SET stock_quantity=stock_quantity+@quantity,{versionChange}
                    updated_at=now() WHERE id=@id
                """,connection,tx);
            restore.Parameters.AddWithValue("quantity",line.Quantity);
            restore.Parameters.AddWithValue("id",line.Variant??line.Listing.Value);
            if(await restore.ExecuteNonQueryAsync(ct)!=1)
                return Results.Conflict(new{error="Inventory reconciliation is required; cancellation was not saved."});
            if(line.Variant is not null)
            {
                await using var parent=new NpgsqlCommand("""
                    UPDATE app.product_listing SET status='published',version=version+1,updated_at=now()
                    WHERE id=@listing AND status='sold_out'
                      AND EXISTS(SELECT 1 FROM app.listing_variant v WHERE v.listing_id=@listing
                        AND v.is_active AND v.stock_quantity>0)
                    """,connection,tx);
                parent.Parameters.AddWithValue("listing",line.Listing.Value);
                await parent.ExecuteNonQueryAsync(ct);
            }
        }
        await using(var log=new NpgsqlCommand("""
            INSERT INTO app.order_cancellation(order_id,actor_user_id,actor_role,reason,inventory_restored)
            VALUES(@order,@actor,@role,@reason,true);
            INSERT INTO app.sales_order_status_history(order_id,from_status,to_status,actor_user_id,actor_role,note)
            VALUES(@order,@before,'cancelled',@actor,@role,@reason)
            """,connection,tx))
        {
            log.Parameters.AddWithValue("order",orderId);log.Parameters.AddWithValue("actor",actor);
            log.Parameters.AddWithValue("role",role);log.Parameters.AddWithValue("reason",reason);
            log.Parameters.AddWithValue("before",before);await log.ExecuteNonQueryAsync(ct);
        }
        await using(var shipment=new NpgsqlCommand("""
            WITH changed AS (UPDATE app.shipment SET status='cancelled',version=version+1,updated_at=now()
                WHERE order_id=@order AND status IN ('placed','confirmed','processing') RETURNING id)
            INSERT INTO app.shipment_event(shipment_id,event_type,actor_user_id,note)
            SELECT id,'cancelled',@actor,@reason FROM changed
            """,connection,tx))
        {
            shipment.Parameters.AddWithValue("order",orderId);shipment.Parameters.AddWithValue("actor",actor);
            shipment.Parameters.AddWithValue("reason",reason);await shipment.ExecuteNonQueryAsync(ct);
        }
        if(paymentMethod=="safepay_sandbox")
        {
            await using var obligation=new NpgsqlCommand("""
                INSERT INTO app.trove_refund_resolution(order_id,amount_minor,state,method)
                VALUES(@order,@amount,'pending_provider','safepay_sandbox')
                ON CONFLICT DO NOTHING
                """,connection,tx);
            obligation.Parameters.AddWithValue("order",orderId);
            obligation.Parameters.AddWithValue("amount",checked((long)decimal.Round(amount*100,0)));
            await obligation.ExecuteNonQueryAsync(ct);
        }
        var recipient=role=="seller"?buyerId:sellerId;
        await NotificationEndpoints.Add(connection,tx,recipient,"trove","trove_order_cancelled",
            "TROVE order cancelled",paymentMethod=="safepay_sandbox"?
                "The order was cancelled. Its paid amount requires a separate refund resolution.":
                "The unfulfilled Cash on Delivery order was cancelled and reserved stock was restored.",
            "trove_order",orderId,role=="seller"?$"/account/orders/{orderId}":$"/dashboard/new-products/orders/{orderId}",
            $"order:{orderId}:cancelled:{role}",ct);
        await tx.CommitAsync(ct);
        return Results.Ok(new{status="cancelled",inventoryRestored=true,
            refundState=paymentMethod=="safepay_sandbox"?"pending_provider":null});
    }

    private static async Task<IResult> Archive(Guid orderId,ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase db,CancellationToken ct)=>await SetArchive(orderId,true,principal,profiles,db,ct);
    private static async Task<IResult> Restore(Guid orderId,ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase db,CancellationToken ct)=>await SetArchive(orderId,false,principal,profiles,db,ct);
    private static async Task<IResult> SectionCounts(ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase db,CancellationToken ct)
    {
        var seller=await TroveProductEndpoints.ResolveSeller(principal,profiles,db,ct);
        if(seller.Error is not null)return seller.Error;
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var command=new NpgsqlCommand("""
            SELECT count(*) FILTER(WHERE a.order_id IS NULL),
              count(*) FILTER(WHERE a.order_id IS NULL AND o.status='pending'),
              count(*) FILTER(WHERE a.order_id IS NULL AND o.status='confirmed'),
              count(*) FILTER(WHERE a.order_id IS NULL AND o.status='processing'),
              count(*) FILTER(WHERE a.order_id IS NULL AND o.status='completed'),
              count(*) FILTER(WHERE a.order_id IS NULL AND o.status='cancelled'),
              count(*) FILTER(WHERE a.order_id IS NOT NULL),
              (SELECT count(*) FROM app.return_request r JOIN app.sales_order own ON own.id=r.order_id
                WHERE own.store_id=@store AND r.status IN ('requested','approved','received'))
            FROM app.sales_order o LEFT JOIN app.trove_order_archive a
              ON a.order_id=o.id AND a.restored_at IS NULL
            WHERE o.store_id=@store
            """,connection);
        command.Parameters.AddWithValue("store",seller.Value!.Value.StoreId);
        await using var row=await command.ExecuteReaderAsync(ct);await row.ReadAsync(ct);
        return Results.Ok(new{all=row.GetInt64(0),pending=row.GetInt64(1),confirmed=row.GetInt64(2),
            processing=row.GetInt64(3),completed=row.GetInt64(4),cancelled=row.GetInt64(5),
            archived=row.GetInt64(6),returns=row.GetInt64(7)});
    }
    private static async Task<IResult> SetArchive(Guid orderId,bool archive,ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var seller=await TroveProductEndpoints.ResolveSeller(principal,profiles,db,ct);
        if(seller.Error is not null)return seller.Error;
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx=await connection.BeginTransactionAsync(ct);
        await using var read=new NpgsqlCommand("""
            SELECT o.status,o.payment_method,o.payment_state,
                EXISTS(SELECT 1 FROM app.trove_order_archive a WHERE a.order_id=o.id AND a.restored_at IS NULL),
                EXISTS(SELECT 1 FROM app.return_request r WHERE r.order_id=o.id AND r.status IN ('requested','approved','received')),
                EXISTS(SELECT 1 FROM app.trove_refund_resolution f WHERE f.order_id=o.id AND f.state IN ('pending_provider','pending_offline'))
            FROM app.sales_order o WHERE o.id=@order AND o.store_id=@store FOR UPDATE OF o
            """,connection,tx);
        read.Parameters.AddWithValue("order",orderId);read.Parameters.AddWithValue("store",seller.Value!.Value.StoreId);
        string status,method,payment;bool currentlyArchived,openReturn,openRefund;
        await using(var row=await read.ExecuteReaderAsync(ct))
        {
            if(!await row.ReadAsync(ct))return Results.NotFound();
            status=row.GetString(0);method=row.GetString(1);payment=row.GetString(2);
            currentlyArchived=row.GetBoolean(3);openReturn=row.GetBoolean(4);openRefund=row.GetBoolean(5);
        }
        if(archive && (status is not ("completed" or "cancelled" or "returned") || openReturn || openRefund ||
            (status=="completed" && method=="cod" && payment=="not_collected") ||
            (status=="cancelled" && method=="safepay_sandbox" && payment=="sandbox_confirmed")))
            return Results.Conflict(new{error="Resolve fulfillment, return and refund obligations before archiving this order."});
        if(currentlyArchived==archive)return Results.Ok(new{archived=archive,alreadyApplied=true});
        await using var update=new NpgsqlCommand(archive?"""
            INSERT INTO app.trove_order_archive(order_id,store_id,archived_by,archived_at,restored_at,restored_by)
            VALUES(@order,@store,@actor,now(),NULL,NULL)
            ON CONFLICT(order_id) DO UPDATE SET archived_by=@actor,archived_at=now(),restored_at=NULL,restored_by=NULL
            """:"""
            UPDATE app.trove_order_archive SET restored_at=now(),restored_by=@actor
            WHERE order_id=@order AND store_id=@store AND restored_at IS NULL
            """,connection,tx);
        update.Parameters.AddWithValue("order",orderId);update.Parameters.AddWithValue("store",seller.Value.Value.StoreId);
        update.Parameters.AddWithValue("actor",seller.Value.Value.UserId);
        await update.ExecuteNonQueryAsync(ct);await tx.CommitAsync(ct);
        return Results.Ok(new{archived=archive,alreadyApplied=false});
    }

    private static async Task<IResult> RecordOfflineRefund(Guid orderId,Guid refundId,OfflineRefundInput input,
        ClaimsPrincipal principal,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var seller=await TroveProductEndpoints.ResolveSeller(principal,profiles,db,ct);
        if(seller.Error is not null)return seller.Error;
        var method=input.Method?.Trim();var reference=input.Reference?.Trim();
        if(string.IsNullOrWhiteSpace(method)||method.Length>80||string.IsNullOrWhiteSpace(reference)||reference.Length>120)
            return Results.BadRequest(new{error="Provide the offline refund method and a non-sensitive reference."});
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx=await connection.BeginTransactionAsync(ct);
        await using var cmd=new NpgsqlCommand("""
            UPDATE app.trove_refund_resolution f SET state='offline_recorded',recorded_by=@actor,
                recorded_at=now(),offline_method=@method,offline_reference=@reference
            FROM app.sales_order o WHERE f.id=@refund AND f.order_id=@order AND o.id=f.order_id
                AND o.store_id=@store AND f.method='cod' AND f.state='pending_offline'
            RETURNING o.buyer_user_id
            """,connection,tx);
        cmd.Parameters.AddWithValue("refund",refundId);cmd.Parameters.AddWithValue("order",orderId);
        cmd.Parameters.AddWithValue("store",seller.Value!.Value.StoreId);
        cmd.Parameters.AddWithValue("actor",seller.Value.Value.UserId);
        cmd.Parameters.AddWithValue("method",method);cmd.Parameters.AddWithValue("reference",reference);
        if(await cmd.ExecuteScalarAsync(ct) is not Guid buyerId)
            return Results.Conflict(new{error="This offline refund is unavailable or already recorded."});
        await NotificationEndpoints.Add(connection,tx,buyerId,"trove","return_status_changed",
            "Offline refund recorded","The seller recorded an offline COD refund. Check its reference in your return history.",
            "trove_order",orderId,$"/account/orders/{orderId}",$"offline-refund:{refundId}",ct);
        await tx.CommitAsync(ct);
        return Results.Ok(new{state="offline_recorded",source="seller_recorded_offline"});
    }
}
