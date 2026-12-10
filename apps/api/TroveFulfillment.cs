using Npgsql;

namespace Conflumix.Api;

public static class TroveFulfillment
{
    public static async Task EnsurePaidShipment(NpgsqlConnection connection,NpgsqlTransaction tx,
        Guid orderId,CancellationToken ct)
    {
        await using var command=new NpgsqlCommand("""
            SELECT o.buyer_user_id,seller.user_id,o.reference,o.delivery_method_snapshot,
              o.processing_min_days_snapshot,o.processing_max_days_snapshot,
              o.transit_min_days_snapshot,o.transit_max_days_snapshot
            FROM app.sales_order o JOIN app.seller_profile seller ON seller.id=o.seller_profile_id
            WHERE o.id=@order AND o.payment_state='sandbox_confirmed'
              AND o.inventory_restored_at IS NULL
            """,connection,tx);
        command.Parameters.AddWithValue("order",orderId);
        Guid buyer,sellerUser;string reference,method;int pmin,pmax,tmin,tmax;
        await using(var reader=await command.ExecuteReaderAsync(ct))
        {
            if(!await reader.ReadAsync(ct)||reader.IsDBNull(3))return; // Historical orders lack a delivery contract.
            buyer=reader.GetGuid(0);sellerUser=reader.GetGuid(1);reference=reader.GetString(2);
            method=reader.GetString(3);pmin=reader.GetInt32(4);pmax=reader.GetInt32(5);
            tmin=reader.GetInt32(6);tmax=reader.GetInt32(7);
        }
        var terms=new TroveShippingCalculator.Terms(method,"",0,0,pmin,pmax,tmin,tmax,true,null);
        var range=TroveShippingCalculator.Estimate(DateTime.UtcNow,terms);
        var shipmentId=Guid.NewGuid();
        await using var insert=new NpgsqlCommand("""
            INSERT INTO app.shipment(id,order_id,tracking_reference,method,original_estimate_from,original_estimate_to)
            VALUES (@id,@order,@reference,@method,@from,@to)
            ON CONFLICT(order_id) DO NOTHING
            """,connection,tx);
        insert.Parameters.AddWithValue("id",shipmentId);
        insert.Parameters.AddWithValue("order",orderId);
        insert.Parameters.AddWithValue("reference",$"CFX-SHP-{shipmentId:N}".ToUpperInvariant());
        insert.Parameters.AddWithValue("method",method);
        insert.Parameters.AddWithValue("from",range.From);
        insert.Parameters.AddWithValue("to",range.To);
        if(await insert.ExecuteNonQueryAsync(ct)==1)
        {
            await using var snapshot=new NpgsqlCommand("""
                UPDATE app.sales_order SET original_delivery_from=@from,original_delivery_to=@to
                WHERE id=@order AND original_delivery_from IS NULL
                """,connection,tx);
            snapshot.Parameters.AddWithValue("order",orderId);
            snapshot.Parameters.AddWithValue("from",range.From);
            snapshot.Parameters.AddWithValue("to",range.To);
            await snapshot.ExecuteNonQueryAsync(ct);
            await using var milestone=new NpgsqlCommand("""
                INSERT INTO app.shipment_event(shipment_id,event_type,note)
                VALUES (@shipment,'placed','Safepay Sandbox payment verified')
                """,connection,tx);
            milestone.Parameters.AddWithValue("shipment",shipmentId);
            await milestone.ExecuteNonQueryAsync(ct);
        }
        await NotificationEndpoints.Add(connection,tx,buyer,"trove","trove_payment_confirmed",
            "TROVE payment confirmed",$"Safepay Sandbox payment for {reference} was verified.",
            "trove_order",orderId,$"/new-products/checkout/result?orderId={orderId}",
            $"order:{orderId}:buyer:paid",ct);
        await NotificationEndpoints.Add(connection,tx,sellerUser,"trove","trove_payment_confirmed",
            "Paid TROVE order ready",$"Payment for {reference} was verified. Review fulfillment.",
            "trove_order",orderId,$"/dashboard/new-products/orders/{orderId}",
            $"order:{orderId}:seller:paid",ct);
    }
}
