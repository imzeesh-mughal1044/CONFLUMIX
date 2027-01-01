using Npgsql;

namespace Conflumix.Api;

// Accepted offers hold one item for the approved 24-hour window. Expiry is
// server-owned so the listing does not depend on a browser visit to reopen.
internal sealed class ReuseReservationExpiryService(
    IServiceProvider services, ILogger<ReuseReservationExpiryService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await ReleaseExpired(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception error) { logger.LogError("RELAY reservation expiry check failed; category {Category}.", error.GetType().Name); }
            try { if (!await timer.WaitForNextTickAsync(stoppingToken)) break; }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task ReleaseExpired(CancellationToken ct)
    {
        using var scope = services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<ConflumixDatabase>();
        if (database.DataSource is null) return;
        await using var db = await database.DataSource.OpenObservedConnectionAsync(ct);
        await using var tx = await db.BeginTransactionAsync(ct);
        var expired = new List<(Guid Reservation, Guid Listing, Guid? Offer, Guid Buyer, Guid Seller, DateTime ExpiresAt)>();
        await using (var select = new NpgsqlCommand("""
            select id,listing_id,offer_id,holder_user_id,seller_user_id,expires_at
            from app.reuse_reservation
            where status='active' and expires_at<=now()
            order by expires_at,id limit 25 for update skip locked
            """, db, tx))
        await using (var rows = await select.ExecuteReaderAsync(ct))
            while (await rows.ReadAsync(ct)) expired.Add((rows.GetGuid(0), rows.GetGuid(1),
                rows.IsDBNull(2)?null:rows.GetGuid(2), rows.GetGuid(3), rows.GetGuid(4),rows.GetDateTime(5)));

        foreach (var item in expired)
        {
            await using (var update = new NpgsqlCommand("""
                update app.reuse_reservation set status='expired',released_at=now(),
                  release_reason='Reservation deadline expired',version=version+1
                where id=@id and status='active'
                """, db, tx))
            { update.Parameters.AddWithValue("id", item.Reservation); await update.ExecuteNonQueryAsync(ct); }
            await using (var listing = new NpgsqlCommand("""
                update app.reuse_listing set status='active',version=version+1,updated_at=now()
                where id=@id and status='reserved'
                """, db, tx))
            { listing.Parameters.AddWithValue("id", item.Listing); await listing.ExecuteNonQueryAsync(ct); }
            await ReuseReservationEndpoints.Event(db,tx,item.Reservation,null,"expired",item.ExpiresAt,null,
                "Reservation deadline expired",ct);
            Guid? negotiation = null; int version = 0;
            if(item.Offer is Guid offerId)
            await using (var thread = new NpgsqlCommand("""
                update app.reuse_negotiation n set status='expired',version=version+1,updated_at=now()
                from app.reuse_offer o where o.id=@offer and o.negotiation_id=n.id
                  and n.status='accepted' and n.accepted_offer_id=@offer
                returning n.id,n.version
                """, db, tx))
            {
                thread.Parameters.AddWithValue("offer", offerId);
                await using var row = await thread.ExecuteReaderAsync(ct);
                if (await row.ReadAsync(ct)) { negotiation = row.GetGuid(0); version = row.GetInt32(1); }
            }
            if (negotiation.HasValue)
            {
                await using (var history = new NpgsqlCommand("""
                    insert into app.reuse_negotiation_event(negotiation_id,version,action)
                    values(@id,@version,'expired')
                    """, db, tx))
                { history.Parameters.AddWithValue("id", negotiation.Value); history.Parameters.AddWithValue("version", version); await history.ExecuteNonQueryAsync(ct); }
            }
            foreach (var recipient in new[] { item.Buyer, item.Seller })
                await NotificationEndpoints.Add(db, tx, recipient, "reuse", "offer_expired", "RELAY reservation expired",
                    "The reservation ended. The item is available again.",
                    negotiation.HasValue?"reuse_negotiation":"reuse_reservation",
                    negotiation??item.Reservation,
                    negotiation.HasValue?$"/reuse/offers/{negotiation.Value}":$"/reuse/reservations/{item.Reservation}",
                    $"reuse-reservation-expired:{item.Reservation}:{recipient}", ct);
        }
        await tx.CommitAsync(ct);
        if (expired.Count > 0) logger.LogInformation("Released {Count} expired RELAY reservations", expired.Count);
    }
}
