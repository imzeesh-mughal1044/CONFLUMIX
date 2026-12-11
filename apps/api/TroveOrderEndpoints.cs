using System.Security.Claims;
using Npgsql;

namespace Conflumix.Api;

public static class TroveOrderEndpoints
{
    private sealed record StatusChange(string ExpectedStatus,string NextStatus,int Version,string? Note);
    private sealed record CancelOrder(string Reason);

    public static IEndpointRouteBuilder MapTroveOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var buyer=app.MapGroup("/api/trove/orders").RequireAuthorization().RequireRateLimiting("seller");
        buyer.MapGet("",ListBuyer);
        buyer.MapGet("/{orderId:guid}",GetBuyer);
        buyer.MapPost("/{orderId:guid}/verify-safepay",VerifySafepay)
            .RequireRateLimiting("seller-review");
        buyer.MapPost("/{orderId:guid}/resume-safepay",ResumeSafepay)
            .RequireRateLimiting("seller-review");
        var seller=app.MapGroup("/api/seller/trove/orders").RequireAuthorization().RequireRateLimiting("seller");
        seller.MapGet("",ListSeller);
        seller.MapGet("/actionable-count",ActionableCount);
        seller.MapGet("/{orderId:guid}",GetSeller);
        seller.MapPost("/{orderId:guid}/status",ChangeStatus);
        seller.MapPost("/{orderId:guid}/record-cod-settlement",RecordCodSettlement);
        return app;
    }

    private static async Task<(Guid? Id,IResult? Error)> Buyer(ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        if (db.DataSource is null) return (null,Results.StatusCode(503));
        var profile=await profiles.EnsureAsync(principal,ct);
        if (profile is null) return (null,Results.Unauthorized());
        return profile.Status=="active" ? (profile.AccountId,null) : (null,Results.Forbid());
    }

    private static async Task<IResult> ListBuyer(HttpRequest request,ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase db,CancellationToken ct)
    {
        var buyer=await Buyer(principal,profiles,db,ct);
        if (buyer.Error is not null) return buyer.Error;
        return await List(db,"buyer_user_id",buyer.Id!.Value,request,false,ct);
    }

    private static async Task<IResult> ListSeller(HttpRequest request,ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase db,CancellationToken ct)
    {
        var seller=await TroveProductEndpoints.ResolveSeller(principal,profiles,db,ct);
        if (seller.Error is not null) return seller.Error;
        return await List(db,"store_id",seller.Value!.Value.StoreId,request,true,ct);
    }

    private static async Task<IResult> List(ConflumixDatabase db,string scopeColumn,Guid scope,
        HttpRequest request,bool sellerView,CancellationToken ct)
    {
        var query=request.Query["q"].ToString().Trim();
        var status=request.Query["status"].ToString().Trim();
        var sort=request.Query["sort"].ToString().Trim();
        var archived=sellerView && request.Query["archived"]=="true";
        if (query.Length>80 || (status.Length>0 && status is not (
            "pending" or "confirmed" or "processing" or "completed" or "cancelled" or
            "return_requested" or "return_approved" or "return_rejected" or "returned")) ||
            (sort.Length>0 && sort is not ("newest" or "oldest")))
            return Results.BadRequest(new { error="Invalid order filters." });
        var page=int.TryParse(request.Query["page"],out var parsedPage) ? parsedPage : 1;
        var pageSize=int.TryParse(request.Query["pageSize"],out var parsedSize) ? parsedSize : 25;
        if (page is < 1 or > 10000 || pageSize is < 1 or > 50)
            return Results.BadRequest(new { error="Invalid page or page size." });
        await using var connection=await db.DataSource!.OpenConnectionAsync(ct);
        var predicate=$"{scopeColumn}=@scope AND (@status='' OR status=@status) AND " +
            "(@pattern='' OR reference ILIKE @pattern OR store_name_snapshot ILIKE @pattern OR EXISTS " +
            "(SELECT 1 FROM app.sales_order_item item WHERE item.order_id=app.sales_order.id " +
            "AND item.title_snapshot ILIKE @pattern))";
        if(sellerView)predicate+=archived?
            " AND EXISTS(SELECT 1 FROM app.trove_order_archive a WHERE a.order_id=app.sales_order.id AND a.restored_at IS NULL)":
            " AND NOT EXISTS(SELECT 1 FROM app.trove_order_archive a WHERE a.order_id=app.sales_order.id AND a.restored_at IS NULL)";
        long total;
        await using (var count=new NpgsqlCommand($"SELECT count(*) FROM app.sales_order WHERE {predicate}",connection))
        {
            count.Parameters.AddWithValue("scope",scope);
            count.Parameters.AddWithValue("status",status);
            count.Parameters.AddWithValue("pattern",query.Length==0?"":$"%{query}%");
            total=(long)(await count.ExecuteScalarAsync(ct))!;
        }
        var direction=sort=="oldest" ? "ASC" : "DESC";
        await using var command=new NpgsqlCommand($"""
            SELECT id,reference,store_name_snapshot,status,payment_method,payment_state,
                   subtotal,discount_total,total,currency,placed_at,updated_at,version
            FROM app.sales_order WHERE {predicate}
            ORDER BY placed_at {direction},id {direction} LIMIT @size OFFSET @offset
            """,connection);
        command.Parameters.AddWithValue("scope",scope);
        command.Parameters.AddWithValue("status",status);
        command.Parameters.AddWithValue("pattern",query.Length==0?"":$"%{query}%");
        command.Parameters.AddWithValue("size",pageSize);
        command.Parameters.AddWithValue("offset",(page-1)*pageSize);
        var rows=new List<object>();
        await using var reader=await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            rows.Add(new { id=reader.GetGuid(0),reference=reader.GetString(1),
                storeName=reader.IsDBNull(2)?null:reader.GetString(2),
                status=reader.GetString(3),paymentMethod=reader.IsDBNull(4)?null:reader.GetString(4),
                paymentState=reader.GetString(5),subtotal=reader.GetDecimal(6),
                discountTotal=reader.GetDecimal(7),total=reader.GetDecimal(8),
                currency=reader.GetString(9).Trim(),placedAt=reader.GetDateTime(10),
                updatedAt=reader.GetDateTime(11),version=reader.GetInt32(12) });
        return Results.Ok(new { items=rows,page,pageSize,total,hasMore=(long)page*pageSize<total });
    }

    private static async Task<IResult> GetBuyer(Guid orderId,ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase db,IConfiguration configuration,CancellationToken ct)
    {
        var buyer=await Buyer(principal,profiles,db,ct);
        if (buyer.Error is not null) return buyer.Error;
        return await Get(db,orderId,"buyer_user_id",buyer.Id!.Value,false,configuration,ct);
    }

    private static async Task<IResult> GetSeller(Guid orderId,ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase db,IConfiguration configuration,CancellationToken ct)
    {
        var seller=await TroveProductEndpoints.ResolveSeller(principal,profiles,db,ct);
        if (seller.Error is not null) return seller.Error;
        return await Get(db,orderId,"store_id",seller.Value!.Value.StoreId,true,configuration,ct);
    }

    private static async Task<IResult> Get(ConflumixDatabase db,Guid orderId,string scopeColumn,
        Guid scope,bool sellerView,IConfiguration configuration,CancellationToken ct)
    {
        await using var connection=await db.DataSource!.OpenConnectionAsync(ct);
        await using var command=new NpgsqlCommand($"""
            SELECT reference,store_name_snapshot,status,payment_method,payment_state,
                   subtotal,discount_total,total,currency,placed_at,completed_at,updated_at,
                   version,buyer_contact_snapshot,delivery_address_snapshot,return_policy_snapshot,
                   offline_settled_at,
                   (SELECT delivered_at FROM app.shipment WHERE order_id=app.sales_order.id),
                   EXISTS(SELECT 1 FROM app.trove_order_archive a
                       WHERE a.order_id=app.sales_order.id AND a.restored_at IS NULL),
                   (SELECT status FROM app.shipment WHERE order_id=app.sales_order.id)
            FROM app.sales_order WHERE id=@order AND {scopeColumn}=@scope
            """,connection);
        command.Parameters.AddWithValue("order",orderId);
        command.Parameters.AddWithValue("scope",scope);
        object order;
        await using (var reader=await command.ExecuteReaderAsync(ct))
        {
            if (!await reader.ReadAsync(ct)) return Results.NotFound();
            order=new { id=orderId,reference=reader.GetString(0),
                storeName=reader.IsDBNull(1)?null:reader.GetString(1),
                status=reader.GetString(2),paymentMethod=reader.IsDBNull(3)?null:reader.GetString(3),
                paymentState=reader.GetString(4),subtotal=reader.GetDecimal(5),
                discountTotal=reader.GetDecimal(6),total=reader.GetDecimal(7),
                currency=reader.GetString(8).Trim(),placedAt=reader.GetDateTime(9),
                completedAt=reader.IsDBNull(10)?(DateTime?)null:reader.GetDateTime(10),
                updatedAt=reader.GetDateTime(11),version=reader.GetInt32(12),
                buyerContact=reader.IsDBNull(13)?null:reader.GetString(13),
                deliveryAddress=reader.IsDBNull(14)?null:reader.GetString(14),
                returnPolicy=reader.IsDBNull(15)?null:reader.GetString(15),
                offlineSettledAt=reader.IsDBNull(16)?(DateTime?)null:reader.GetDateTime(16),
                deliveredAt=reader.IsDBNull(17)?(DateTime?)null:reader.GetDateTime(17),
                returnDeadlineUtc=reader.IsDBNull(17)?(DateTimeOffset?)null:
                    TroveReturnPolicy.Deadline(reader.GetDateTime(17),configuration),
                returnRequestWindowOpen=!reader.IsDBNull(17)&&
                    DateTimeOffset.UtcNow<=TroveReturnPolicy.Deadline(reader.GetDateTime(17),configuration),
                archived=sellerView&&reader.GetBoolean(18),
                shipmentStatus=reader.IsDBNull(19)?null:reader.GetString(19) };
        }
        var items=new List<object>();
        await using (var item=new NpgsqlCommand("""
            SELECT id,listing_id,variant_id,title_snapshot,sku_snapshot,
                   category_name_snapshot,quantity,unit_price,original_unit_price,
                   promotion_name,subtotal
            FROM app.sales_order_item WHERE order_id=@order ORDER BY id
            """,connection))
        {
            item.Parameters.AddWithValue("order",orderId);
            await using var reader=await item.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
                items.Add(new { id=reader.GetGuid(0),listingId=reader.IsDBNull(1)?(Guid?)null:reader.GetGuid(1),
                    variantId=reader.IsDBNull(2)?(Guid?)null:reader.GetGuid(2),
                    title=reader.GetString(3),sku=reader.IsDBNull(4)?null:reader.GetString(4),
                    category=reader.IsDBNull(5)?null:reader.GetString(5),quantity=reader.GetInt32(6),
                    unitPrice=reader.GetDecimal(7),baseUnitPrice=reader.IsDBNull(8)?(decimal?)null:reader.GetDecimal(8),
                    promotion=reader.IsDBNull(9)?null:reader.GetString(9),lineTotal=reader.GetDecimal(10) });
        }
        var history=new List<object>();
        await using (var eventQuery=new NpgsqlCommand("""
            SELECT from_status,to_status,actor_role,note,occurred_at
            FROM app.sales_order_status_history WHERE order_id=@order
            ORDER BY occurred_at,id
            """,connection))
        {
            eventQuery.Parameters.AddWithValue("order",orderId);
            await using var reader=await eventQuery.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
                history.Add(new { from=reader.IsDBNull(0)?null:reader.GetString(0),
                    to=reader.GetString(1),actorRole=reader.GetString(2),
                    note=reader.IsDBNull(3)?null:reader.GetString(3),at=reader.GetDateTime(4) });
        }
        var refunds=new List<object>();
        await using(var refundQuery=new NpgsqlCommand("""
            SELECT id,return_request_id,amount_minor,state,method,recorded_at,offline_method,offline_reference
            FROM app.trove_refund_resolution WHERE order_id=@order ORDER BY created_at,id
            """,connection))
        {
            refundQuery.Parameters.AddWithValue("order",orderId);
            await using var reader=await refundQuery.ExecuteReaderAsync(ct);
            while(await reader.ReadAsync(ct))refunds.Add(new{id=reader.GetGuid(0),
                returnRequestId=reader.IsDBNull(1)?(Guid?)null:reader.GetGuid(1),
                amountMinor=reader.GetInt64(2),state=reader.GetString(3),method=reader.GetString(4),
                recordedAt=reader.IsDBNull(5)?(DateTime?)null:reader.GetDateTime(5),
                offlineMethod=reader.IsDBNull(6)?null:reader.GetString(6),
                offlineReference=reader.IsDBNull(7)?null:reader.GetString(7)});
        }
        return Results.Ok(new { order,items,history,refunds,sellerView });
    }

    private static async Task<IResult> ActionableCount(ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var seller=await TroveProductEndpoints.ResolveSeller(principal,profiles,db,ct);
        if(seller.Error is not null)return seller.Error;
        await using var connection=await db.DataSource!.OpenConnectionAsync(ct);
        await using var command=new NpgsqlCommand("""
            SELECT count(*) FROM app.sales_order o
            WHERE o.store_id=@store AND
              ((o.status='pending' AND o.payment_method='cod' AND o.payment_state='not_collected') OR
               (o.status='pending' AND o.payment_method='safepay_sandbox' AND o.payment_state='sandbox_confirmed') OR
               EXISTS(SELECT 1 FROM app.shipment s WHERE s.order_id=o.id AND s.status='failed_delivery'))
            """,connection);
        command.Parameters.AddWithValue("store",seller.Value!.Value.StoreId);
        return Results.Ok(new{count=(long)(await command.ExecuteScalarAsync(ct)??0L)});
    }

    private static async Task<IResult> ChangeStatus(Guid orderId,StatusChange request,
        ClaimsPrincipal principal,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var seller=await TroveProductEndpoints.ResolveSeller(principal,profiles,db,ct);
        if (seller.Error is not null) return seller.Error;
        if (!((request.ExpectedStatus,request.NextStatus) is
            ("pending","confirmed") or ("confirmed","processing") or ("processing","completed")) ||
            request.Version<1 || request.Note?.Length>500)
            return Results.BadRequest(new { error="Unsupported order status change." });
        await using var connection=await db.DataSource!.OpenConnectionAsync(ct);
        await using var tx=await connection.BeginTransactionAsync(ct);
        await using var update=new NpgsqlCommand("""
            UPDATE app.sales_order SET status=@next,version=version+1,updated_at=now(),
                completed_at=CASE WHEN @next='completed' THEN now() ELSE completed_at END
            WHERE id=@order AND store_id=@store AND status=@expected AND version=@version
              AND NOT EXISTS (SELECT 1 FROM app.shipment WHERE order_id=@order)
              AND ((payment_method='cod' AND payment_state IN ('not_collected','offline_recorded'))
                   OR (payment_method='safepay_sandbox' AND payment_state='sandbox_confirmed'))
            RETURNING buyer_user_id
            """,connection,tx);
        update.Parameters.AddWithValue("order",orderId);
        update.Parameters.AddWithValue("store",seller.Value!.Value.StoreId);
        update.Parameters.AddWithValue("expected",request.ExpectedStatus);
        update.Parameters.AddWithValue("next",request.NextStatus);
        update.Parameters.AddWithValue("version",request.Version);
        if (await update.ExecuteScalarAsync(ct) is null)
            return Results.Conflict(new { error="Order changed or is unavailable. Refresh before updating." });
        await using var history=new NpgsqlCommand("""
            INSERT INTO app.sales_order_status_history
              (order_id,from_status,to_status,actor_user_id,actor_role,note)
            VALUES (@order,@expected,@next,@actor,'seller',@note)
            """,connection,tx);
        history.Parameters.AddWithValue("order",orderId);
        history.Parameters.AddWithValue("expected",request.ExpectedStatus);
        history.Parameters.AddWithValue("next",request.NextStatus);
        history.Parameters.AddWithValue("actor",seller.Value.Value.UserId);
        history.Parameters.AddWithValue("note",(object?)request.Note?.Trim()??DBNull.Value);
        await history.ExecuteNonQueryAsync(ct);
        await tx.CommitAsync(ct);
        return Results.Ok(new { status=request.NextStatus,version=request.Version+1 });
    }

    private static async Task<IResult> RecordCodSettlement(Guid orderId,ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var seller=await TroveProductEndpoints.ResolveSeller(principal,profiles,db,ct);
        if (seller.Error is not null) return seller.Error;
        await using var connection=await db.DataSource!.OpenConnectionAsync(ct);
        await using var tx=await connection.BeginTransactionAsync(ct);
        await using var order=new NpgsqlCommand("""
            UPDATE app.sales_order SET payment_state='offline_recorded',
                offline_settled_at=now(),offline_settled_by=@actor,updated_at=now()
            WHERE id=@order AND store_id=@store AND payment_method='cod'
              AND payment_state='not_collected' AND status='completed'
            RETURNING buyer_user_id
            """,connection,tx);
        order.Parameters.AddWithValue("order",orderId);
        order.Parameters.AddWithValue("store",seller.Value!.Value.StoreId);
        order.Parameters.AddWithValue("actor",seller.Value.Value.UserId);
        if (await order.ExecuteScalarAsync(ct) is not Guid buyerId)
            return Results.Conflict(new { error="COD settlement is unavailable or was already recorded." });
        await using var payment=new NpgsqlCommand("""
            UPDATE app.payment SET state='offline_recorded',updated_at=now()
            WHERE subject_type='trove_order' AND subject_id=@order AND method='cod'
              AND state='not_collected'
            """,connection,tx);
        payment.Parameters.AddWithValue("order",orderId);
        if (await payment.ExecuteNonQueryAsync(ct)!=1)
            return Results.Conflict(new { error="The payment record needs reconciliation." });
        await NotificationEndpoints.Add(connection,tx,buyerId,"trove","trove_order_updated",
            "Cash receipt recorded","The seller recorded offline cash receipt for your delivered TROVE order.",
            "trove_order",orderId,$"/new-products/checkout/result?orderId={orderId}",
            $"order:{orderId}:cod-settled",ct);
        await tx.CommitAsync(ct);
        return Results.Ok(new { paymentState="offline_recorded",source="seller_recorded_cash" });
    }

    private static async Task<IResult> CancelBuyer(Guid orderId,CancelOrder request,
        ClaimsPrincipal principal,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var buyer=await Buyer(principal,profiles,db,ct);
        if (buyer.Error is not null) return buyer.Error;
        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Length>500)
            return Results.BadRequest(new { error="Provide a cancellation reason." });
        await using var connection=await db.DataSource!.OpenConnectionAsync(ct);
        await using var tx=await connection.BeginTransactionAsync(ct);
        await using var order=new NpgsqlCommand("""
            UPDATE app.sales_order SET status='cancelled',inventory_restored_at=now(),
              version=version+1,updated_at=now()
            WHERE id=@order AND buyer_user_id=@buyer AND status='pending'
              AND payment_method='cod' AND payment_state='not_collected'
              AND inventory_restored_at IS NULL
            RETURNING id
            """,connection,tx);
        order.Parameters.AddWithValue("order",orderId);
        order.Parameters.AddWithValue("buyer",buyer.Id!.Value);
        if (await order.ExecuteScalarAsync(ct) is null)
            return Results.Conflict(new { error="This order can no longer be cancelled here." });
        await using (var items=new NpgsqlCommand("""
            SELECT listing_id,variant_id,quantity FROM app.sales_order_item WHERE order_id=@order
            ORDER BY listing_id,variant_id
            """,connection,tx))
        {
            items.Parameters.AddWithValue("order",orderId);
            var rows=new List<(Guid?,Guid?,int)>();
            await using (var reader=await items.ExecuteReaderAsync(ct))
                while (await reader.ReadAsync(ct))
                    rows.Add((reader.IsDBNull(0)?null:reader.GetGuid(0),
                        reader.IsDBNull(1)?null:reader.GetGuid(1),reader.GetInt32(2)));
            foreach (var row in rows)
            {
                if (row.Item1 is null) continue;
                var table=row.Item2 is null ? "app.product_listing" : "app.listing_variant";
                await using var restore=new NpgsqlCommand($"""
                    UPDATE {table} SET stock_quantity=stock_quantity+@qty,updated_at=now()
                    WHERE id=@id
                    """,connection,tx);
                restore.Parameters.AddWithValue("id",(object?)row.Item2??row.Item1.Value);
                restore.Parameters.AddWithValue("qty",row.Item3);
                await restore.ExecuteNonQueryAsync(ct);
            }
        }
        await using (var cancel=new NpgsqlCommand("""
            INSERT INTO app.order_cancellation
                (order_id,actor_user_id,actor_role,reason,inventory_restored)
            VALUES (@order,@buyer,'buyer',@reason,true)
            """,connection,tx))
        {
            cancel.Parameters.AddWithValue("order",orderId);
            cancel.Parameters.AddWithValue("buyer",buyer.Id.Value);
            cancel.Parameters.AddWithValue("reason",request.Reason.Trim());
            await cancel.ExecuteNonQueryAsync(ct);
        }
        await using (var history=new NpgsqlCommand("""
            INSERT INTO app.sales_order_status_history
              (order_id,from_status,to_status,actor_user_id,actor_role,note)
            VALUES (@order,'pending','cancelled',@buyer,'buyer',@reason)
            """,connection,tx))
        {
            history.Parameters.AddWithValue("order",orderId);
            history.Parameters.AddWithValue("buyer",buyer.Id.Value);
            history.Parameters.AddWithValue("reason",request.Reason.Trim());
            await history.ExecuteNonQueryAsync(ct);
        }
        await using(var shipment=new NpgsqlCommand("""
            WITH changed AS (
              UPDATE app.shipment SET status='cancelled',version=version+1,updated_at=now()
              WHERE order_id=@order AND status='placed' RETURNING id
            )
            INSERT INTO app.shipment_event(shipment_id,event_type,actor_user_id,note)
            SELECT id,'cancelled',@buyer,@reason FROM changed
            """,connection,tx))
        {
            shipment.Parameters.AddWithValue("order",orderId);
            shipment.Parameters.AddWithValue("buyer",buyer.Id.Value);
            shipment.Parameters.AddWithValue("reason",request.Reason.Trim());
            await shipment.ExecuteNonQueryAsync(ct);
        }
        await using(var storeOwner=new NpgsqlCommand("""
            SELECT sp.user_id FROM app.sales_order o JOIN app.store st ON st.id=o.store_id
            JOIN app.seller_profile sp ON sp.id=st.seller_profile_id
            WHERE o.id=@order
            """,connection,tx))
        {
            storeOwner.Parameters.AddWithValue("order",orderId);
            if(await storeOwner.ExecuteScalarAsync(ct) is Guid sellerId)
                await NotificationEndpoints.Add(connection,tx,sellerId,"trove","trove_order_cancelled",
                    "TROVE order cancelled","A buyer cancelled an unfulfilled Cash on Delivery order.",
                    "trove_order",orderId,$"/dashboard/new-products/orders/{orderId}",
                    $"order:{orderId}:cancelled:seller",ct);
        }
        await NotificationEndpoints.Add(connection,tx,buyer.Id.Value,"trove","trove_order_cancelled",
            "TROVE order cancelled","Your Cash on Delivery order was cancelled and its reserved stock was restored.",
            "trove_order",orderId,$"/new-products/checkout/result?orderId={orderId}",
            $"order:{orderId}:cancelled:buyer",ct);
        await tx.CommitAsync(ct);
        return Results.Ok(new { status="cancelled",inventoryRestored=true });
    }

    private static async Task<IResult> VerifySafepay(Guid orderId,ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase db,SafepaySandboxClient safepay,CancellationToken ct)
    {
        var buyer=await Buyer(principal,profiles,db,ct);
        if (buyer.Error is not null) return buyer.Error;
        if (!safepay.IsConfigured) return Results.StatusCode(503);
        await using var connection=await db.DataSource!.OpenConnectionAsync(ct);
        string tracker;
        long amount;
        Guid attemptId;
        Guid paymentId;
        await using (var lookup=new NpgsqlCommand("""
            SELECT a.id,a.payment_id,a.tracker_token,a.amount_minor
            FROM app.sales_order o JOIN app.payment_attempt a ON a.order_id=o.id
            WHERE o.id=@order AND o.buyer_user_id=@buyer AND o.payment_method='safepay_sandbox'
            ORDER BY a.started_at DESC LIMIT 1
            """,connection))
        {
            lookup.Parameters.AddWithValue("order",orderId);
            lookup.Parameters.AddWithValue("buyer",buyer.Id!.Value);
            await using var reader=await lookup.ExecuteReaderAsync(ct);
            if (!await reader.ReadAsync(ct)) return Results.NotFound();
            attemptId=reader.GetGuid(0);
            paymentId=reader.GetGuid(1);
            if (reader.IsDBNull(2)) return Results.Ok(new { paymentState="reconciliation_required" });
            tracker=reader.GetString(2);
            amount=reader.GetInt64(3);
        }
        (string State,long AmountMinor,string Currency,string Tracker) verified;
        try { verified=await safepay.FetchAsync(tracker,ct); }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException or
            InvalidOperationException or System.Text.Json.JsonException)
        {
            return Results.StatusCode(503);
        }
        await using var tx=await connection.BeginTransactionAsync(ct);
        string currentState;
        bool restored;
        await using (var lockOrder=new NpgsqlCommand("""
            SELECT payment_state,inventory_restored_at IS NOT NULL FROM app.sales_order
            WHERE id=@order AND buyer_user_id=@buyer FOR UPDATE
            """,connection,tx))
        {
            lockOrder.Parameters.AddWithValue("order",orderId);
            lockOrder.Parameters.AddWithValue("buyer",buyer.Id!.Value);
            await using var reader=await lockOrder.ExecuteReaderAsync(ct);
            if (!await reader.ReadAsync(ct)) return Results.NotFound();
            currentState=reader.GetString(0);
            restored=reader.GetBoolean(1);
        }
        if (verified.Tracker!=tracker || verified.AmountMinor!=amount || verified.Currency!="PKR")
        {
            await using var mismatch=new NpgsqlCommand("""
                UPDATE app.sales_order SET payment_state='reconciliation_required',updated_at=now()
                  WHERE id=@order AND payment_state<>'sandbox_confirmed';
                UPDATE app.payment SET state='reconciliation_required',updated_at=now()
                  WHERE id=@payment AND state<>'sandbox_confirmed';
                UPDATE app.payment_attempt SET state='reconciliation_required',failure_code='provider_mismatch'
                  WHERE id=@attempt AND state<>'confirmed';
                """,connection,tx);
            mismatch.Parameters.AddWithValue("order",orderId);
            mismatch.Parameters.AddWithValue("payment",paymentId);
            mismatch.Parameters.AddWithValue("attempt",attemptId);
            await mismatch.ExecuteNonQueryAsync(ct);
            await tx.CommitAsync(ct);
            return Results.Conflict(new { error="Provider amount, currency or tracker did not match. Reconciliation is required." });
        }
        if (verified.State=="TRACKER_ENDED" && !restored &&
            currentState is ("pending_sandbox" or "reconciliation_required" or "sandbox_failed"))
        {
            await using var confirmed=new NpgsqlCommand("""
                UPDATE app.payment_attempt SET state='confirmed',verified_at=now()
                  WHERE id=@attempt;
                UPDATE app.payment SET state='sandbox_confirmed',updated_at=now()
                  WHERE id=@payment;
                UPDATE app.sales_order SET payment_state='sandbox_confirmed',updated_at=now()
                  WHERE id=@order;
                """,connection,tx);
            confirmed.Parameters.AddWithValue("attempt",attemptId);
            confirmed.Parameters.AddWithValue("payment",paymentId);
            confirmed.Parameters.AddWithValue("order",orderId);
            await confirmed.ExecuteNonQueryAsync(ct);
            currentState="sandbox_confirmed";
            await TroveFulfillment.EnsurePaidShipment(connection,tx,orderId,ct);
        }
        else if (verified.State=="TRACKER_ENDED" && restored)
        {
            currentState="reconciliation_required";
            await using var mismatch=new NpgsqlCommand("""
                UPDATE app.sales_order SET payment_state='reconciliation_required',updated_at=now()
                  WHERE id=@order;
                UPDATE app.payment SET state='reconciliation_required',updated_at=now()
                  WHERE id=@payment;
                """,connection,tx);
            mismatch.Parameters.AddWithValue("order",orderId);
            mismatch.Parameters.AddWithValue("payment",paymentId);
            await mismatch.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);
        return Results.Ok(new { paymentState=currentState,providerState=verified.State });
    }

    private static async Task<IResult> ResumeSafepay(Guid orderId,ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase db,SafepaySandboxClient safepay,CancellationToken ct)
    {
        var buyer=await Buyer(principal,profiles,db,ct);
        if (buyer.Error is not null) return buyer.Error;
        if (!safepay.IsConfigured) return Results.StatusCode(503);
        await using var connection=await db.DataSource!.OpenConnectionAsync(ct);
        await using var command=new NpgsqlCommand("""
            SELECT a.tracker_token FROM app.sales_order o JOIN app.payment_attempt a ON a.order_id=o.id
            WHERE o.id=@order AND o.buyer_user_id=@buyer AND o.payment_method='safepay_sandbox'
              AND o.payment_state='pending_sandbox' AND o.inventory_restored_at IS NULL
              AND o.reservation_expires_at>now() AND a.state='pending'
            ORDER BY a.started_at DESC LIMIT 1
            """,connection);
        command.Parameters.AddWithValue("order",orderId);
        command.Parameters.AddWithValue("buyer",buyer.Id!.Value);
        if (await command.ExecuteScalarAsync(ct) is not string tracker)
            return Results.Conflict(new { error="This Safepay checkout can no longer be resumed." });
        try { return Results.Ok(new { checkoutUrl=await safepay.ResumeAsync(orderId,tracker,ct) }); }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException or
            InvalidOperationException or System.Text.Json.JsonException)
        {
            return Results.StatusCode(503);
        }
    }
}
