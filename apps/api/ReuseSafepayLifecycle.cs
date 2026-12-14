using Npgsql;

namespace Conflumix.Api;

// Safepay remains the single provider client and signed webhook boundary.
// This class supplies only RELAY's order and availability transitions.
internal static class ReuseSafepayLifecycle
{
    internal static async Task<bool> TryProcessWebhook(NpgsqlConnection db,
        SafepaySandboxClient safepay,string tracker,Guid eventId,CancellationToken ct)
    {
        Guid orderId;
        await using(var lookup=new NpgsqlCommand("""
            SELECT a.reuse_transaction_id FROM app.payment_attempt a
            JOIN app.payment p ON p.id=a.payment_id AND p.mode='reuse'
              AND p.subject_type='reuse_transaction' AND p.subject_id=a.reuse_transaction_id
            WHERE a.tracker_token=@tracker AND a.reuse_transaction_id IS NOT NULL
            """,db))
        {lookup.Parameters.AddWithValue("tracker",tracker);
            if(await lookup.ExecuteScalarAsync(ct) is not Guid found)return false;
            orderId=found;}
        await Reconcile(db,safepay,orderId,eventId,ct);
        return true;
    }

    internal static async Task<object?> VerifyForBuyer(NpgsqlConnection db,
        SafepaySandboxClient safepay,Guid orderId,Guid buyer,CancellationToken ct)
    {
        await using(var check=new NpgsqlCommand("""
            SELECT id FROM app.reuse_transaction WHERE id=@id AND buyer_user_id=@buyer
              AND payment_method='safepay_sandbox'
            """,db))
        {check.Parameters.AddWithValue("id",orderId);check.Parameters.AddWithValue("buyer",buyer);
            if(await check.ExecuteScalarAsync(ct) is null)return null;}
        await Reconcile(db,safepay,orderId,null,ct);
        await using var read=new NpgsqlCommand("""
            SELECT status,payment_state FROM app.reuse_transaction WHERE id=@id
            """,db);
        read.Parameters.AddWithValue("id",orderId);
        await using var row=await read.ExecuteReaderAsync(ct);
        return await row.ReadAsync(ct)?new{status=row.GetString(0),paymentState=row.GetString(1)}:null;
    }

    internal static async Task Reconcile(NpgsqlConnection db,SafepaySandboxClient safepay,
        Guid orderId,Guid? eventId,CancellationToken ct)
    {
        Guid attemptId,paymentId;string tracker;long amount;
        await using(var read=new NpgsqlCommand("""
            SELECT a.id,a.payment_id,a.tracker_token,a.amount_minor
            FROM app.payment_attempt a JOIN app.payment p ON p.id=a.payment_id
              AND p.mode='reuse' AND p.subject_type='reuse_transaction'
              AND p.subject_id=a.reuse_transaction_id
            WHERE a.reuse_transaction_id=@order AND a.tracker_token IS NOT NULL
            ORDER BY a.started_at DESC LIMIT 1
            """,db))
        {read.Parameters.AddWithValue("order",orderId);
            await using var row=await read.ExecuteReaderAsync(ct);
            if(!await row.ReadAsync(ct))return;
            attemptId=row.GetGuid(0);paymentId=row.GetGuid(1);tracker=row.GetString(2);amount=row.GetInt64(3);}
        var verified=await safepay.FetchAsync(tracker,ct);
        await using var tx=await db.BeginTransactionAsync(ct);
        Guid listingId,buyerId,sellerId;int quantity;string status,paymentState,deliveryMethod;
        bool restored;
        await using(var lockOrder=new NpgsqlCommand("""
            SELECT listing_id,buyer_user_id,seller_user_id,quantity,status,payment_state,
              delivery_method,inventory_restored_at IS NOT NULL
            FROM app.reuse_transaction WHERE id=@order FOR UPDATE
            """,db,tx))
        {lockOrder.Parameters.AddWithValue("order",orderId);
            await using var row=await lockOrder.ExecuteReaderAsync(ct);
            if(!await row.ReadAsync(ct))return;
            listingId=row.GetGuid(0);buyerId=row.GetGuid(1);sellerId=row.GetGuid(2);
            quantity=row.GetInt32(3);status=row.GetString(4);paymentState=row.GetString(5);
            deliveryMethod=row.IsDBNull(6)?"":row.GetString(6);restored=row.GetBoolean(7);}
        if(paymentState=="sandbox_confirmed"||paymentState is "sandbox_cancelled" or "sandbox_expired")
        {await MarkEvent(db,tx,eventId,attemptId,"processed",ct);await tx.CommitAsync(ct);return;}
        if(verified.Tracker!=tracker||verified.AmountMinor!=amount||verified.Currency!="PKR"||restored&&verified.State=="TRACKER_ENDED")
        {
            await using var mismatch=new NpgsqlCommand("""
                UPDATE app.payment_attempt SET state='reconciliation_required',failure_code='provider_mismatch'
                WHERE id=@attempt AND state<>'confirmed';
                UPDATE app.payment SET state='reconciliation_required',updated_at=now()
                WHERE id=@payment AND state<>'sandbox_confirmed';
                UPDATE app.reuse_transaction SET payment_state='reconciliation_required',updated_at=now()
                WHERE id=@order AND payment_state<>'sandbox_confirmed';
                """,db,tx);
            mismatch.Parameters.AddWithValue("attempt",attemptId);mismatch.Parameters.AddWithValue("payment",paymentId);
            mismatch.Parameters.AddWithValue("order",orderId);await mismatch.ExecuteNonQueryAsync(ct);
            await MarkEvent(db,tx,eventId,attemptId,"reconciliation_required",ct);
            await tx.CommitAsync(ct);return;
        }
        if(verified.State=="TRACKER_ENDED")
        {
            await using(var paid=new NpgsqlCommand("""
                UPDATE app.payment_attempt SET state='confirmed',verified_at=now()
                WHERE id=@attempt AND state<>'confirmed';
                UPDATE app.payment SET state='sandbox_confirmed',updated_at=now()
                WHERE id=@payment AND state<>'sandbox_confirmed';
                UPDATE app.reuse_transaction SET status='purchased',payment_state='sandbox_confirmed',
                  updated_at=now(),version=version+1
                WHERE id=@order AND status='pending' AND payment_state IN
                  ('pending_sandbox','reconciliation_required');
                UPDATE app.reuse_listing SET status='sold',version=version+1,updated_at=now()
                WHERE id=@listing AND status='reserved' AND quantity=0;
                """,db,tx))
            {paid.Parameters.AddWithValue("attempt",attemptId);paid.Parameters.AddWithValue("payment",paymentId);
                paid.Parameters.AddWithValue("order",orderId);paid.Parameters.AddWithValue("listing",listingId);
                await paid.ExecuteNonQueryAsync(ct);}
            if(status=="pending")
            {
                await Event(db,tx,orderId,"pending","purchased","Safepay Sandbox payment verified",ct);
                if(deliveryMethod is "seller_delivery" or "courier")
                    await EnsureShipment(db,tx,orderId,buyerId,ct);
                await NotificationEndpoints.Add(db,tx,sellerId,"reuse","reuse_order_status",
                    "RELAY payment verified","A buyer's Sandbox payment was verified. Fulfillment can begin.",
                    "reuse_transaction",orderId,$"/dashboard/reuse/orders/{orderId}",
                    $"reuse-order:{orderId}:seller:verified",ct);
            }
        }
        else if(verified.State is "TRACKER_CANCELLED" or "TRACKER_EXPIRED")
        {
            var state=verified.State=="TRACKER_CANCELLED"?"sandbox_cancelled":"sandbox_expired";
            var attemptState=verified.State=="TRACKER_CANCELLED"?"cancelled":"expired";
            if(!restored)
            {
                await using(var restore=new NpgsqlCommand("""
                    UPDATE app.reuse_listing SET quantity=quantity+@qty,
                      status=CASE WHEN status IN ('sold','reserved') AND NOT EXISTS(
                        SELECT 1 FROM app.reuse_reservation r WHERE r.listing_id=@listing AND r.status='active')
                        THEN 'active' ELSE status END,
                      version=version+1,updated_at=now() WHERE id=@listing
                    """,db,tx))
                {restore.Parameters.AddWithValue("listing",listingId);restore.Parameters.AddWithValue("qty",quantity);
                    await restore.ExecuteNonQueryAsync(ct);}
            }
            await using(var failed=new NpgsqlCommand("""
                UPDATE app.payment_attempt SET state=@attempt_state,verified_at=now()
                WHERE id=@attempt;
                UPDATE app.payment SET state=@state,updated_at=now() WHERE id=@payment;
                UPDATE app.reuse_transaction SET status='cancelled',payment_state=@state,
                  inventory_restored_at=COALESCE(inventory_restored_at,now()),
                  updated_at=now(),version=version+1
                WHERE id=@order AND status='pending';
                """,db,tx))
            {failed.Parameters.AddWithValue("attempt_state",attemptState);failed.Parameters.AddWithValue("state",state);
                failed.Parameters.AddWithValue("attempt",attemptId);failed.Parameters.AddWithValue("payment",paymentId);
                failed.Parameters.AddWithValue("order",orderId);await failed.ExecuteNonQueryAsync(ct);}
            if(status=="pending")
            {
                await Event(db,tx,orderId,"pending","cancelled","Safepay Sandbox tracker ended without payment",ct);
                await NotificationEndpoints.Add(db,tx,buyerId,"reuse","reuse_order_status",
                    "RELAY payment did not complete","The Sandbox checkout ended without payment; item availability was restored.",
                    "reuse_transaction",orderId,$"/account/reuse/orders/{orderId}",
                    $"reuse-order:{orderId}:buyer:payment-ended",ct);
            }
        }
        await MarkEvent(db,tx,eventId,attemptId,"processed",ct);
        await tx.CommitAsync(ct);
    }

    private static async Task EnsureShipment(NpgsqlConnection db,NpgsqlTransaction tx,Guid orderId,
        Guid buyer,CancellationToken ct)
    {
        await using(var exists=new NpgsqlCommand("SELECT id FROM app.shipment WHERE reuse_transaction_id=@order",db,tx))
        {exists.Parameters.AddWithValue("order",orderId);
            if(await exists.ExecuteScalarAsync(ct) is Guid)return;}
        await using var cmd=new NpgsqlCommand("""
            SELECT delivery_method,delivery_charge,processing_min_days_snapshot,
              processing_max_days_snapshot,transit_min_days_snapshot,transit_max_days_snapshot
            FROM app.reuse_transaction WHERE id=@order
            """,db,tx);
        cmd.Parameters.AddWithValue("order",orderId);
        TroveShippingCalculator.Terms? terms=null;
        await using(var row=await cmd.ExecuteReaderAsync(ct))
            if(await row.ReadAsync(ct) && !row.IsDBNull(2) && !row.IsDBNull(3) &&
                !row.IsDBNull(4) && !row.IsDBNull(5))
                terms=new TroveShippingCalculator.Terms(row.GetString(0),"pakistan",row.GetDecimal(1),
                    1,row.GetInt32(2),row.GetInt32(3),row.GetInt32(4),row.GetInt32(5),true,null);
        if(terms is null)return;
        await ReuseCheckoutEndpoints.CreateShipment(db,tx,orderId,buyer,terms,
            TroveShippingCalculator.Estimate(DateTime.UtcNow,terms),ct);
    }

    private static async Task Event(NpgsqlConnection db,NpgsqlTransaction tx,Guid orderId,
        string from,string to,string note,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand("""
            INSERT INTO app.reuse_transaction_event(transaction_id,from_status,to_status,note)
            VALUES(@id,@from,@to,@note)
            """,db,tx);
        cmd.Parameters.AddWithValue("id",orderId);cmd.Parameters.AddWithValue("from",from);
        cmd.Parameters.AddWithValue("to",to);cmd.Parameters.AddWithValue("note",note);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static async Task MarkEvent(NpgsqlConnection db,NpgsqlTransaction tx,Guid? eventId,
        Guid attemptId,string state,CancellationToken ct)
    {
        if(eventId is not Guid id)return;
        await using var cmd=new NpgsqlCommand("""
            UPDATE app.payment_provider_event SET attempt_id=@attempt,
              processing_state=@state,processed_at=now()
            WHERE id=@id AND processing_state='received'
            """,db,tx);
        cmd.Parameters.AddWithValue("id",id);cmd.Parameters.AddWithValue("attempt",attemptId);
        cmd.Parameters.AddWithValue("state",state);await cmd.ExecuteNonQueryAsync(ct);
    }

    internal static async Task ProcessDue(NpgsqlConnection db,SafepaySandboxClient safepay,CancellationToken ct)
    {
        Guid orderId;
        await using(var due=new NpgsqlCommand("""
            SELECT a.reuse_transaction_id FROM app.payment_attempt a
            JOIN app.reuse_transaction t ON t.id=a.reuse_transaction_id
            WHERE a.reuse_transaction_id IS NOT NULL AND a.state='pending'
              AND a.tracker_token IS NOT NULL AND a.expires_at<=now()
              AND t.payment_state='pending_sandbox'
            ORDER BY a.expires_at,a.id LIMIT 1
            """,db))
        {if(await due.ExecuteScalarAsync(ct) is not Guid found)return;orderId=found;}
        await Reconcile(db,safepay,orderId,null,ct);
    }
}
