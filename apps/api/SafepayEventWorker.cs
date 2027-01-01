using Npgsql;

namespace Conflumix.Api;

public sealed class SafepayEventWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<SafepayEventWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer=new PeriodicTimer(TimeSpan.FromSeconds(5));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessOne(stoppingToken);
                await ProcessExpiredReservation(stoppingToken);
            }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                logger.LogError("Safepay webhook reconciliation failed; the event remains pending.; category {Category}.", error.GetType().Name);
            }
            try { await timer.WaitForNextTickAsync(stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task ProcessOne(CancellationToken ct)
    {
        using var scope=scopeFactory.CreateScope();
        var db=scope.ServiceProvider.GetRequiredService<ConflumixDatabase>();
        var safepay=scope.ServiceProvider.GetRequiredService<SafepaySandboxClient>();
        var configuration=scope.ServiceProvider.GetRequiredService<IConfiguration>();
        if (db.DataSource is null || !safepay.IsConfigured ||
            string.IsNullOrWhiteSpace(configuration["Safepay:WebhookSecret"])) return;
        await using var connection=await db.DataSource.OpenObservedConnectionAsync(ct);
        Guid eventId;
        string eventType;
        string? tracker;
        DateTime receivedAt;
        await using (var pending=new NpgsqlCommand("""
            SELECT id,event_type,tracker_token,received_at FROM app.payment_provider_event
            WHERE processing_state='received'
            ORDER BY received_at,id LIMIT 1
            """,connection))
        {
            await using var reader=await pending.ExecuteReaderAsync(ct);
            if (!await reader.ReadAsync(ct)) return;
            eventId=reader.GetGuid(0);
            eventType=reader.GetString(1);
            tracker=reader.IsDBNull(2)?null:reader.GetString(2);
            receivedAt=reader.GetDateTime(3);
        }
        if (eventType is not ("payment.succeeded" or "payment.failed") || tracker is null)
        {
            await MarkEvent(connection,eventId,"ignored",ct);
            return;
        }
        if (await HavenContributionEndpoints.TryProcessMoneyWebhook(connection,safepay,tracker,eventId,ct))
            return;
        if (await ForgePaymentEndpoints.TryProcessWebhook(connection,safepay,tracker,eventId,ct))
            return;
        if (await ReuseSafepayLifecycle.TryProcessWebhook(connection,safepay,tracker,eventId,ct))
            return;
        Guid attemptId;
        Guid paymentId;
        Guid orderId;
        long expectedAmount;
        await using (var lookup=new NpgsqlCommand("""
            SELECT attempt.id,attempt.payment_id,attempt.order_id,attempt.amount_minor
            FROM app.payment_attempt attempt JOIN app.payment payment
              ON payment.id=attempt.payment_id AND payment.subject_id=attempt.order_id
              AND payment.subject_type='trove_order' AND payment.mode='trove'
            WHERE attempt.tracker_token=@tracker AND attempt.provider='safepay'
              AND attempt.environment='sandbox'
            """,connection))
        {
            lookup.Parameters.AddWithValue("tracker",tracker);
            await using var reader=await lookup.ExecuteReaderAsync(ct);
            if (!await reader.ReadAsync(ct))
            {
                await reader.CloseAsync();
                if (DateTime.UtcNow-receivedAt>TimeSpan.FromMinutes(1))
                    await MarkEvent(connection,eventId,"ignored",ct);
                return; // A new tracker may be stored just after this event.
            }
            attemptId=reader.GetGuid(0);
            paymentId=reader.GetGuid(1);
            orderId=reader.GetGuid(2);
            expectedAmount=reader.GetInt64(3);
        }
        (string State,long AmountMinor,string Currency,string Tracker) verified;
        try { verified=await safepay.FetchAsync(tracker,ct); }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException or
            InvalidOperationException or System.Text.Json.JsonException)
        {
            logger.LogWarning("Safepay reporter lookup failed for a verified webhook event; retrying later.");
            return;
        }
        var identityMatches=verified.Tracker==tracker && verified.AmountMinor==expectedAmount &&
            verified.Currency=="PKR";
        await using var tx=await connection.BeginTransactionAsync(ct);
        bool inventoryRestored;
        await using (var lockOrder=new NpgsqlCommand("SELECT inventory_restored_at IS NOT NULL FROM app.sales_order WHERE id=@order FOR UPDATE",connection,tx))
        {
            lockOrder.Parameters.AddWithValue("order",orderId);
            inventoryRestored=(bool)(await lockOrder.ExecuteScalarAsync(ct)??true);
        }
        if (!identityMatches)
        {
            await using var mismatch=new NpgsqlCommand("""
                UPDATE app.payment_attempt SET state='reconciliation_required',failure_code='provider_mismatch'
                WHERE id=@attempt AND state<>'confirmed';
                UPDATE app.sales_order SET payment_state='reconciliation_required',updated_at=now()
                WHERE id=@order AND payment_state<>'sandbox_confirmed';
                UPDATE app.payment SET state='reconciliation_required',updated_at=now()
                WHERE id=@payment AND state<>'sandbox_confirmed';
                UPDATE app.payment_provider_event
                SET attempt_id=@attempt,processing_state='reconciliation_required',processed_at=now()
                WHERE id=@event AND processing_state='received';
                """,connection,tx);
            mismatch.Parameters.AddWithValue("attempt",attemptId);
            mismatch.Parameters.AddWithValue("order",orderId);
            mismatch.Parameters.AddWithValue("payment",paymentId);
            mismatch.Parameters.AddWithValue("event",eventId);
            await mismatch.ExecuteNonQueryAsync(ct);
            logger.LogError("Safepay tracker, amount or currency mismatch for order {OrderId}.",orderId);
        }
        else if (verified.State=="TRACKER_ENDED")
        {
            if (inventoryRestored)
            {
                await SetReconciliation(connection,tx,orderId,attemptId,paymentId,
                    "paid_after_inventory_restored",ct);
                await MarkEventInTransaction(connection,tx,eventId,attemptId,"reconciliation_required",ct);
                await tx.CommitAsync(ct);
                return;
            }
            await using var confirmed=new NpgsqlCommand("""
                UPDATE app.payment_attempt SET state='confirmed',verified_at=now()
                WHERE id=@attempt AND state<>'confirmed';
                UPDATE app.sales_order SET payment_state='sandbox_confirmed',updated_at=now()
                WHERE id=@order AND payment_state IN ('pending_sandbox','reconciliation_required','sandbox_failed');
                UPDATE app.payment SET state='sandbox_confirmed',updated_at=now()
                WHERE id=@payment AND state IN ('pending_sandbox','reconciliation_required','sandbox_failed');
                UPDATE app.payment_provider_event
                SET attempt_id=@attempt,processing_state='processed',processed_at=now()
                WHERE id=@event AND processing_state='received';
                """,connection,tx);
            confirmed.Parameters.AddWithValue("attempt",attemptId);
            confirmed.Parameters.AddWithValue("order",orderId);
            confirmed.Parameters.AddWithValue("payment",paymentId);
            confirmed.Parameters.AddWithValue("event",eventId);
            await confirmed.ExecuteNonQueryAsync(ct);
            await TroveFulfillment.EnsurePaidShipment(connection,tx,orderId,ct);
        }
        else
        {
            await using var observed=new NpgsqlCommand("""
                UPDATE app.payment_provider_event
                SET attempt_id=@attempt,processing_state='processed',processed_at=now()
                WHERE id=@event AND processing_state='received'
                """,connection,tx);
            observed.Parameters.AddWithValue("attempt",attemptId);
            observed.Parameters.AddWithValue("event",eventId);
            await observed.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);
    }

    private static async Task MarkEvent(NpgsqlConnection connection,Guid id,string state,CancellationToken ct)
    {
        await using var command=new NpgsqlCommand("""
            UPDATE app.payment_provider_event
            SET processing_state=@state,processed_at=now()
            WHERE id=@id AND processing_state='received'
            """,connection);
        command.Parameters.AddWithValue("state",state);
        command.Parameters.AddWithValue("id",id);
        await command.ExecuteNonQueryAsync(ct);
    }

    private static async Task MarkEventInTransaction(NpgsqlConnection connection,NpgsqlTransaction tx,
        Guid eventId,Guid attemptId,string state,CancellationToken ct)
    {
        await using var command=new NpgsqlCommand("""
            UPDATE app.payment_provider_event SET attempt_id=@attempt,processing_state=@state,
              processed_at=now() WHERE id=@event AND processing_state='received'
            """,connection,tx);
        command.Parameters.AddWithValue("attempt",attemptId);
        command.Parameters.AddWithValue("state",state);
        command.Parameters.AddWithValue("event",eventId);
        await command.ExecuteNonQueryAsync(ct);
    }

    private async Task ProcessExpiredReservation(CancellationToken ct)
    {
        using var scope=scopeFactory.CreateScope();
        var db=scope.ServiceProvider.GetRequiredService<ConflumixDatabase>();
        var safepay=scope.ServiceProvider.GetRequiredService<SafepaySandboxClient>();
        if (db.DataSource is null || !safepay.IsConfigured) return;
        await using var connection=await db.DataSource.OpenObservedConnectionAsync(ct);
        await ReuseSafepayLifecycle.ProcessDue(connection,safepay,ct);
        Guid orderId;
        Guid attemptId;
        Guid paymentId;
        string tracker;
        long expectedAmount;
        await using (var due=new NpgsqlCommand("""
            SELECT o.id,a.id,a.payment_id,a.tracker_token,a.amount_minor
            FROM app.sales_order o JOIN app.payment_attempt a ON a.order_id=o.id
            WHERE o.payment_state='pending_sandbox' AND o.inventory_restored_at IS NULL
              AND o.reservation_expires_at<now() AND a.state='pending'
              AND a.tracker_token IS NOT NULL
            ORDER BY o.reservation_expires_at,o.id LIMIT 1
            """,connection))
        {
            await using var reader=await due.ExecuteReaderAsync(ct);
            if (!await reader.ReadAsync(ct)) return;
            orderId=reader.GetGuid(0);
            attemptId=reader.GetGuid(1);
            paymentId=reader.GetGuid(2);
            tracker=reader.GetString(3);
            expectedAmount=reader.GetInt64(4);
        }
        (string State,long AmountMinor,string Currency,string Tracker) verified;
        try { verified=await safepay.FetchAsync(tracker,ct); }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException or
            InvalidOperationException or System.Text.Json.JsonException)
        {
            logger.LogWarning("Expired reservation still needs Safepay reporter verification.");
            return;
        }
        await using var tx=await connection.BeginTransactionAsync(ct);
        await using (var lockOrder=new NpgsqlCommand("""
            SELECT id FROM app.sales_order WHERE id=@order AND payment_state='pending_sandbox'
              AND inventory_restored_at IS NULL FOR UPDATE
            """,connection,tx))
        {
            lockOrder.Parameters.AddWithValue("order",orderId);
            if (await lockOrder.ExecuteScalarAsync(ct) is null) return;
        }
        if (verified.Tracker!=tracker || verified.AmountMinor!=expectedAmount || verified.Currency!="PKR")
        {
            await SetReconciliation(connection,tx,orderId,attemptId,paymentId,"provider_mismatch",ct);
        }
        else if (verified.State=="TRACKER_ENDED")
        {
            await using var confirmed=new NpgsqlCommand("""
                UPDATE app.payment_attempt SET state='confirmed',verified_at=now() WHERE id=@attempt;
                UPDATE app.payment SET state='sandbox_confirmed',updated_at=now() WHERE id=@payment;
                UPDATE app.sales_order SET payment_state='sandbox_confirmed',updated_at=now()
                  WHERE id=@order;
                """,connection,tx);
            confirmed.Parameters.AddWithValue("attempt",attemptId);
            confirmed.Parameters.AddWithValue("payment",paymentId);
            confirmed.Parameters.AddWithValue("order",orderId);
            await confirmed.ExecuteNonQueryAsync(ct);
            await TroveFulfillment.EnsurePaidShipment(connection,tx,orderId,ct);
        }
        else if (verified.State is "TRACKER_CANCELLED" or "TRACKER_EXPIRED")
        {
            var state=verified.State=="TRACKER_CANCELLED"?"sandbox_cancelled":"sandbox_expired";
            var attemptState=verified.State=="TRACKER_CANCELLED"?"cancelled":"expired";
            var rows=new List<(Guid? Listing,Guid? Variant,int Quantity)>();
            await using (var items=new NpgsqlCommand("""
                SELECT listing_id,variant_id,quantity FROM app.sales_order_item
                WHERE order_id=@order ORDER BY listing_id,variant_id
                """,connection,tx))
            {
                items.Parameters.AddWithValue("order",orderId);
                await using var reader=await items.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    rows.Add((reader.IsDBNull(0)?null:reader.GetGuid(0),
                        reader.IsDBNull(1)?null:reader.GetGuid(1),reader.GetInt32(2)));
            }
            foreach (var row in rows)
            {
                if (row.Listing is null) continue;
                var table=row.Variant is null ? "app.product_listing" : "app.listing_variant";
                await using var restore=new NpgsqlCommand($"""
                    UPDATE {table} SET stock_quantity=stock_quantity+@qty,updated_at=now()
                    WHERE id=@id
                    """,connection,tx);
                restore.Parameters.AddWithValue("id",(object?)row.Variant??row.Listing.Value);
                restore.Parameters.AddWithValue("qty",row.Quantity);
                await restore.ExecuteNonQueryAsync(ct);
            }
            await using var expired=new NpgsqlCommand("""
                UPDATE app.sales_order SET payment_state=@state,status='cancelled',
                  inventory_restored_at=now(),updated_at=now(),version=version+1
                WHERE id=@order AND inventory_restored_at IS NULL;
                UPDATE app.payment_attempt SET state=@attempt_state,verified_at=now()
                WHERE id=@attempt;
                UPDATE app.payment SET state=@state,updated_at=now() WHERE id=@payment;
                INSERT INTO app.sales_order_status_history
                  (order_id,from_status,to_status,actor_role,note)
                VALUES (@order,'pending','cancelled','system','Safepay Sandbox tracker ended without payment');
                """,connection,tx);
            expired.Parameters.AddWithValue("state",state);
            expired.Parameters.AddWithValue("attempt_state",attemptState);
            expired.Parameters.AddWithValue("order",orderId);
            expired.Parameters.AddWithValue("attempt",attemptId);
            expired.Parameters.AddWithValue("payment",paymentId);
            await expired.ExecuteNonQueryAsync(ct);
            await using var buyer=new NpgsqlCommand("SELECT buyer_user_id FROM app.sales_order WHERE id=@order",connection,tx);
            buyer.Parameters.AddWithValue("order",orderId);
            if(await buyer.ExecuteScalarAsync(ct) is Guid buyerId)
                await NotificationEndpoints.Add(connection,tx,buyerId,"trove","trove_payment_failed",
                    "TROVE Sandbox payment ended","The Safepay Sandbox checkout ended without a verified payment. Reserved stock was released.",
                    "trove_order",orderId,$"/new-products/checkout/result?orderId={orderId}",
                    $"order:{orderId}:buyer:payment-ended",ct);
        }
        else
        {
            await SetReconciliation(connection,tx,orderId,attemptId,paymentId,"expired_nonterminal_tracker",ct);
        }
        await tx.CommitAsync(ct);
    }

    private static async Task SetReconciliation(NpgsqlConnection connection,NpgsqlTransaction tx,
        Guid orderId,Guid attemptId,Guid paymentId,string reason,CancellationToken ct)
    {
        await using var command=new NpgsqlCommand("""
            UPDATE app.sales_order SET payment_state='reconciliation_required',updated_at=now()
              WHERE id=@order;
            UPDATE app.payment_attempt SET state='reconciliation_required',failure_code=@reason
              WHERE id=@attempt;
            UPDATE app.payment SET state='reconciliation_required',updated_at=now()
              WHERE id=@payment;
            """,connection,tx);
        command.Parameters.AddWithValue("order",orderId);
        command.Parameters.AddWithValue("attempt",attemptId);
        command.Parameters.AddWithValue("payment",paymentId);
        command.Parameters.AddWithValue("reason",reason);
        await command.ExecuteNonQueryAsync(ct);
    }
}
