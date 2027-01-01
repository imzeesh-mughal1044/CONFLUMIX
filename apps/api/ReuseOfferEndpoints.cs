using System.Security.Claims;
using Npgsql;

namespace Conflumix.Api;

public static class ReuseOfferEndpoints
{
    public sealed record OfferWrite(Guid ClientId, decimal Amount, string? Message);
    public sealed record OfferAction(int ExpectedVersion, Guid? ClientId, decimal? Amount, string? Message);
    private sealed record Listing(Guid Id, Guid SellerId, string Status, string Availability, bool Negotiable,
        decimal AskingPrice, int Version, string Title, bool Professional);
    private sealed record Thread(Guid Id, Guid ListingId, Guid BuyerId, Guid SellerId, string Status,
        int Version, int ListingVersion, decimal AskingPrice, Guid? AcceptedOfferId);
    private sealed record Proposal(Guid Id, Guid ActorId, decimal Amount, string Status, int Sequence);

    public static void MapReuseOfferEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/reuse/offers").RequireAuthorization().RequireRateLimiting("seller");
        group.MapGet("", List);
        group.MapGet("/{id:guid}", Get);
        group.MapPost("/listings/{listingId:guid}", Create);
        group.MapPost("/{id:guid}/counter", Counter);
        group.MapPost("/{id:guid}/accept", Accept);
        group.MapPost("/{id:guid}/reject", Reject);
        group.MapPost("/{id:guid}/withdraw", Withdraw);
    }

    private static async Task<(Guid? Id, IResult? Error)> Account(ClaimsPrincipal principal,
        ProfileStore profiles, ConflumixDatabase database, CancellationToken ct)
    {
        if (database.DataSource is null) return (null, Results.StatusCode(503));
        var profile = await profiles.EnsureAsync(principal, ct);
        return profile is { Status: "active" } ? (profile.AccountId, null) : (null, Results.Unauthorized());
    }

    private static string? ValidateAmount(decimal amount, string? message) =>
        amount is <= 0 or > 999999999999.99m || message?.Length > 500
            ? "Enter a positive PKR amount and a message of at most 500 characters." : null;

    private static async Task<Listing?> ReadListing(NpgsqlConnection db, NpgsqlTransaction? tx, Guid id,
        bool lockRow, CancellationToken ct)
    {
        await using var command = new NpgsqlCommand($"""
            select l.id,coalesce(l.owner_user_id,s.user_id),l.status,l.availability,l.negotiable,
              l.asking_price,l.version,l.title,l.seller_profile_id is not null
            from app.reuse_listing l
            left join app.seller_profile s on s.id=l.seller_profile_id
            left join app.app_user professional on professional.id=s.user_id and professional.status='active'
            left join app.app_user personal on personal.id=l.owner_user_id and personal.status='active'
            where l.id=@id and (personal.id is not null or
              (professional.id is not null and exists(select 1 from app.seller_participation p
                where p.seller_profile_id=s.id and p.mode='reuse' and p.status='active')
                and exists(select 1 from app.store st where st.seller_profile_id=s.id
                  and st.mode='reuse' and st.status='active')))
            {(lockRow ? "for update of l" : "")}
            """, db, tx);
        command.Parameters.AddWithValue("id", id);
        await using var row = await command.ExecuteReaderAsync(ct);
        return await row.ReadAsync(ct)
            ? new Listing(row.GetGuid(0), row.GetGuid(1), row.GetString(2), row.GetString(3),
                row.GetBoolean(4), row.GetDecimal(5), row.GetInt32(6), row.GetString(7), row.GetBoolean(8))
            : null;
    }

    private static async Task<Thread?> ReadThread(NpgsqlConnection db, NpgsqlTransaction? tx, Guid id,
        Guid actor, bool lockRow, CancellationToken ct)
    {
        await using var command = new NpgsqlCommand($"""
            select id,listing_id,buyer_user_id,seller_user_id,status,version,listing_version,
              asking_price_snapshot,accepted_offer_id
            from app.reuse_negotiation where id=@id and (buyer_user_id=@actor or seller_user_id=@actor)
            {(lockRow ? "for update" : "")}
            """, db, tx);
        command.Parameters.AddWithValue("id", id); command.Parameters.AddWithValue("actor", actor);
        await using var row = await command.ExecuteReaderAsync(ct);
        return await row.ReadAsync(ct)
            ? new Thread(row.GetGuid(0), row.GetGuid(1), row.GetGuid(2), row.GetGuid(3),
                row.GetString(4), row.GetInt32(5), row.GetInt32(6), row.GetDecimal(7),
                row.IsDBNull(8) ? null : row.GetGuid(8)) : null;
    }

    private static async Task<Proposal?> Latest(NpgsqlConnection db, NpgsqlTransaction tx, Guid threadId,
        CancellationToken ct)
    {
        await using var command = new NpgsqlCommand("select id,actor_user_id,amount,status,sequence from app.reuse_offer where negotiation_id=@thread order by sequence desc limit 1 for update", db, tx);
        command.Parameters.AddWithValue("thread", threadId);
        await using var row = await command.ExecuteReaderAsync(ct);
        return await row.ReadAsync(ct) ? new Proposal(row.GetGuid(0), row.GetGuid(1), row.GetDecimal(2), row.GetString(3), row.GetInt32(4)) : null;
    }

    private static async Task<IResult> Create(Guid listingId, OfferWrite request, ClaimsPrincipal principal,
        ProfileStore profiles, ConflumixDatabase database, CancellationToken ct)
    {
        var account = await Account(principal, profiles, database, ct);
        if (account.Error is not null) return account.Error;
        var invalid = ValidateAmount(request.Amount, request.Message);
        if (request.ClientId == Guid.Empty || invalid is not null)
            return Results.BadRequest(new { error = invalid ?? "A valid request identifier is required." });
        await using var db = await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx = await db.BeginTransactionAsync(ct);
        var listing = await ReadListing(db, tx, listingId, true, ct);
        if (listing is null) return Results.NotFound();
        if (!listing.Professional) return Results.Conflict(new { error = "Community sellers arrange any price discussion directly through their chosen contact methods." });
        if (listing.SellerId == account.Id) return Results.BadRequest(new { error = "You cannot offer on your own item." });
        if (listing.Status != "active" || listing.Availability != "available" || !listing.Negotiable)
            return Results.Conflict(new { error = "This item is not available for negotiation." });
        await using (var existing = new NpgsqlCommand("select id,buyer_user_id,listing_id from app.reuse_negotiation where id=@id", db, tx))
        {
            existing.Parameters.AddWithValue("id", request.ClientId);
            await using var row = await existing.ExecuteReaderAsync(ct);
            if (await row.ReadAsync(ct))
                return row.GetGuid(1) == account.Id && row.GetGuid(2) == listingId
                    ? Results.Ok(new { id = request.ClientId, existing = true })
                    : Results.Conflict(new { error = "This request identifier is already in use." });
        }
        await using (var open = new NpgsqlCommand("select exists(select 1 from app.reuse_negotiation where listing_id=@listing and buyer_user_id=@buyer and status='open')", db, tx))
        {
            open.Parameters.AddWithValue("listing", listingId); open.Parameters.AddWithValue("buyer", account.Id!.Value);
            if (await open.ExecuteScalarAsync(ct) is true) return Results.Conflict(new { error = "You already have an open offer for this item." });
        }
        await using (var insert = new NpgsqlCommand("""
            insert into app.reuse_negotiation(id,listing_id,buyer_user_id,seller_user_id,status,
              version,listing_version,asking_price_snapshot)
            values(@id,@listing,@buyer,@seller,'open',1,@version,@asking)
            """, db, tx))
        {
            insert.Parameters.AddWithValue("id", request.ClientId); insert.Parameters.AddWithValue("listing", listingId);
            insert.Parameters.AddWithValue("buyer", account.Id.Value); insert.Parameters.AddWithValue("seller", listing.SellerId);
            insert.Parameters.AddWithValue("version", listing.Version); insert.Parameters.AddWithValue("asking", listing.AskingPrice);
            await insert.ExecuteNonQueryAsync(ct);
        }
        await using (var proposal = new NpgsqlCommand("""
            insert into app.reuse_offer(negotiation_id,sequence,actor_user_id,actor_role,kind,amount,message)
            values(@thread,1,@actor,'buyer','offer',@amount,@message)
            """, db, tx))
        {
            proposal.Parameters.AddWithValue("thread", request.ClientId); proposal.Parameters.AddWithValue("actor", account.Id.Value);
            proposal.Parameters.AddWithValue("amount", request.Amount);
            proposal.Parameters.AddWithValue("message", (object?)request.Message?.Trim() ?? DBNull.Value);
            await proposal.ExecuteNonQueryAsync(ct);
        }
        await Event(db, tx, request.ClientId, 1, account.Id.Value, "submitted", request.Amount, ct);
        await NotificationEndpoints.Add(db, tx, listing.SellerId, "reuse", "offer_received", "New offer received",
            $"An offer was submitted for {listing.Title}.", "reuse_negotiation", request.ClientId,
            $"/reuse/offers/{request.ClientId}", $"reuse-offer-submitted:{request.ClientId}:1", ct);
        await tx.CommitAsync(ct);
        return Results.Created($"/api/reuse/offers/{request.ClientId}", new { id = request.ClientId, version = 1 });
    }

    private static async Task<IResult> List(string? role, int? page, int? pageSize, bool? professionalOnly, ClaimsPrincipal principal,
        ProfileStore profiles, ConflumixDatabase database, CancellationToken ct)
    {
        var account = await Account(principal, profiles, database, ct);
        if (account.Error is not null) return account.Error;
        if (role is not (null or "buying" or "selling") || page is < 1 or > 10000 || pageSize is < 1 or > 50)
            return Results.BadRequest(new { error = "Invalid offer filters." });
        await using var db = await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            select n.id,n.listing_id,l.title,n.status,n.version,n.asking_price_snapshot,
              n.buyer_user_id,n.seller_user_id,o.amount,o.actor_user_id,o.created_at,
              count(*) over() total,
              count(*) filter (where n.status='open') over() open_count,
              count(*) filter (where n.status='accepted') over() accepted_count
            from app.reuse_negotiation n join app.reuse_listing l on l.id=n.listing_id
            join lateral(select amount,actor_user_id,created_at from app.reuse_offer where negotiation_id=n.id order by sequence desc limit 1)o on true
            where ((n.buyer_user_id=@actor and @role<>'selling') or (n.seller_user_id=@actor and @role<>'buying'))
              and (not @professional_only or l.seller_profile_id is not null)
            order by n.updated_at desc,n.id desc limit @limit offset @offset
            """, db);
        cmd.Parameters.AddWithValue("actor", account.Id!.Value); cmd.Parameters.AddWithValue("role", role ?? "");
        cmd.Parameters.AddWithValue("professional_only",professionalOnly??false);
        cmd.Parameters.AddWithValue("limit", pageSize ?? 20); cmd.Parameters.AddWithValue("offset", ((page ?? 1) - 1) * (pageSize ?? 20));
        var items = new List<object>(); long total = 0, openCount = 0, acceptedCount = 0;
        await using var rows = await cmd.ExecuteReaderAsync(ct);
        while (await rows.ReadAsync(ct))
        {
            total = rows.GetInt64(11);
            openCount = rows.GetInt64(12); acceptedCount = rows.GetInt64(13);
            items.Add(new { id = rows.GetGuid(0), listingId = rows.GetGuid(1), listingTitle = rows.GetString(2),
                status = rows.GetString(3), version = rows.GetInt32(4), askingPrice = rows.GetDecimal(5),
                buyerId = rows.GetGuid(6), sellerId = rows.GetGuid(7), currentAmount = rows.GetDecimal(8),
                lastActorId = rows.GetGuid(9), updatedAt = rows.GetDateTime(10) });
        }
        return Results.Ok(new { items, total, openCount, acceptedCount, page = page ?? 1, pageSize = pageSize ?? 20 });
    }

    private static async Task<IResult> Get(Guid id, ClaimsPrincipal principal, ProfileStore profiles,
        ConflumixDatabase database, CancellationToken ct)
    {
        var account = await Account(principal, profiles, database, ct);
        if (account.Error is not null) return account.Error;
        await using var db = await database.DataSource!.OpenObservedConnectionAsync(ct);
        var thread = await ReadThread(db, null, id, account.Id!.Value, false, ct);
        if (thread is null) return Results.NotFound();
        await using var cmd = new NpgsqlCommand("""
            select e.id,e.version,e.actor_user_id,e.action,e.amount,e.created_at,o.message
            from app.reuse_negotiation_event e
            left join app.reuse_offer o on o.negotiation_id=e.negotiation_id and o.sequence=e.version
              and e.action in ('submitted','countered')
            where e.negotiation_id=@id order by e.version
            """, db);
        cmd.Parameters.AddWithValue("id", id);
        var history = new List<object>();
        await using (var rows = await cmd.ExecuteReaderAsync(ct))
            while (await rows.ReadAsync(ct)) history.Add(new { id = rows.GetGuid(0), version = rows.GetInt32(1),
                actorId = rows.IsDBNull(2) ? null : (Guid?)rows.GetGuid(2), action = rows.GetString(3),
                amount = rows.IsDBNull(4) ? null : (decimal?)rows.GetDecimal(4), at = rows.GetDateTime(5),
                message = rows.IsDBNull(6) ? null : rows.GetString(6) });
        decimal? currentAmount = null; Guid? lastActorId = null;
        await using (var current = new NpgsqlCommand("select amount,actor_user_id from app.reuse_offer where negotiation_id=@id order by sequence desc limit 1", db))
        {
            current.Parameters.AddWithValue("id", id);
            await using var row = await current.ExecuteReaderAsync(ct);
            if (await row.ReadAsync(ct)) { currentAmount = row.GetDecimal(0); lastActorId = row.GetGuid(1); }
        }
        DateTime? reservationExpiresAt = null; DateTime? reservationCreatedAt = null;
        Guid? reservationId = null; string? reservationStatus = null;
        if (thread.AcceptedOfferId.HasValue)
        await using (var reservation = new NpgsqlCommand("select status,expires_at,id,created_at from app.reuse_reservation where offer_id=@offer", db))
        {
            reservation.Parameters.AddWithValue("offer", thread.AcceptedOfferId.Value);
            await using var row = await reservation.ExecuteReaderAsync(ct);
            if (await row.ReadAsync(ct)) { reservationStatus = row.GetString(0); reservationExpiresAt = row.GetDateTime(1);
                reservationId = row.GetGuid(2); reservationCreatedAt = row.GetDateTime(3); }
        }
        bool professionalCheckout;
        await using(var kind=new NpgsqlCommand("SELECT seller_profile_id IS NOT NULL FROM app.reuse_listing WHERE id=@id",db))
        {kind.Parameters.AddWithValue("id",thread.ListingId);
            professionalCheckout=await kind.ExecuteScalarAsync(ct) is true;}
        return Results.Ok(new { thread.Id, thread.ListingId, thread.BuyerId, thread.SellerId, thread.Status,
            thread.Version, thread.AskingPrice, thread.AcceptedOfferId, currentAmount, lastActorId,
            reservationStatus, reservationExpiresAt, reservationId, reservationCreatedAt,
            professionalCheckout, history });
    }

    private static async Task<IResult> Counter(Guid id, OfferAction request, ClaimsPrincipal principal,
        ProfileStore profiles, ConflumixDatabase database, SafepaySandboxClient safepay, CancellationToken ct) =>
        await Respond(id, request, "countered", principal, profiles, database, safepay, ct);
    private static async Task<IResult> Accept(Guid id, OfferAction request, ClaimsPrincipal principal,
        ProfileStore profiles, ConflumixDatabase database, SafepaySandboxClient safepay, CancellationToken ct) =>
        await Respond(id, request, "accepted", principal, profiles, database, safepay, ct);
    private static async Task<IResult> Reject(Guid id, OfferAction request, ClaimsPrincipal principal,
        ProfileStore profiles, ConflumixDatabase database, SafepaySandboxClient safepay, CancellationToken ct) =>
        await Respond(id, request, "rejected", principal, profiles, database, safepay, ct);
    private static async Task<IResult> Withdraw(Guid id, OfferAction request, ClaimsPrincipal principal,
        ProfileStore profiles, ConflumixDatabase database, SafepaySandboxClient safepay, CancellationToken ct) =>
        await Respond(id, request, "withdrawn", principal, profiles, database, safepay, ct);

    private static async Task<IResult> Respond(Guid id, OfferAction request, string action,
        ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase database,
        SafepaySandboxClient safepay, CancellationToken ct)
    {
        var account = await Account(principal, profiles, database, ct);
        if (account.Error is not null) return account.Error;
        if (request.ExpectedVersion < 1 || request.Message?.Length > 500 ||
            action == "countered" && (request.ClientId is null || request.ClientId == Guid.Empty || request.Amount is null || ValidateAmount(request.Amount.Value, request.Message) is not null))
            return Results.BadRequest(new { error = "Invalid negotiation action." });
        await using var db = await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx = await db.BeginTransactionAsync(ct);
        Guid listingId;
        await using (var lookup = new NpgsqlCommand("select listing_id from app.reuse_negotiation where id=@id and (buyer_user_id=@actor or seller_user_id=@actor)", db, tx))
        {
            lookup.Parameters.AddWithValue("id", id); lookup.Parameters.AddWithValue("actor", account.Id!.Value);
            if (await lookup.ExecuteScalarAsync(ct) is not Guid found) return Results.NotFound();
            listingId = found;
        }
        var listing = await ReadListing(db, tx, listingId, true, ct);
        if (listing is null) return Results.NotFound();
        var thread = await ReadThread(db, tx, id, account.Id!.Value, true, ct);
        if (thread is null || thread.SellerId != listing.SellerId) return Results.NotFound();
        if (thread.Version != request.ExpectedVersion) return Results.Conflict(new { error = "This negotiation changed. Reload before responding." });
        if (thread.Status != "open") return Results.Conflict(new { error = "This negotiation is closed." });
        var latest = await Latest(db, tx, id, ct);
        if (latest is null || latest.Status != "pending") return Results.Conflict(new { error = "No pending proposal remains." });
        if (action != "withdrawn" && latest.ActorId == account.Id) return Results.Conflict(new { error = "Wait for the other participant to respond." });
        if (action == "withdrawn" && account.Id != thread.BuyerId) return Results.Forbid();
        if (action is "countered" or "accepted")
        {
            if (listing.Status != "active" || listing.Availability != "available" || !listing.Negotiable ||
                listing.Version != thread.ListingVersion)
                return Results.Conflict(new { error = "The listing changed or is no longer available. Start a new negotiation." });
        }
        await using (var update = new NpgsqlCommand("update app.reuse_offer set status=@status,responded_at=now() where id=@offer and status='pending'", db, tx))
        {
            update.Parameters.AddWithValue("offer", latest.Id);
            update.Parameters.AddWithValue("status", action == "countered" ? "countered" : action);
            if (await update.ExecuteNonQueryAsync(ct) != 1) return Results.Conflict(new { error = "The proposal changed." });
        }
        Guid? acceptedOfferId = null;
        if (action == "countered")
        {
            await using var insert = new NpgsqlCommand("""
                insert into app.reuse_offer(id,negotiation_id,sequence,actor_user_id,actor_role,kind,amount,message)
                values(@id,@thread,@sequence,@actor,@role,'counteroffer',@amount,@message)
                """, db, tx);
            insert.Parameters.AddWithValue("id", request.ClientId!.Value); insert.Parameters.AddWithValue("thread", id);
            insert.Parameters.AddWithValue("sequence", latest.Sequence + 1); insert.Parameters.AddWithValue("actor", account.Id!.Value);
            insert.Parameters.AddWithValue("role", account.Id == thread.BuyerId ? "buyer" : "seller");
            insert.Parameters.AddWithValue("amount", request.Amount!.Value);
            insert.Parameters.AddWithValue("message", (object?)request.Message?.Trim() ?? DBNull.Value);
            await insert.ExecuteNonQueryAsync(ct);
        }
        else if (action == "accepted")
        {
            if(listing.Professional && !await ReuseCheckoutEndpoints.HasCommercialSetup(db,tx,listingId,safepay.IsConfigured,ct))
                return Results.Conflict(new{error="Configure seller delivery and COD or Safepay before accepting this offer."});
            acceptedOfferId = latest.Id;
            var reservationId = Guid.NewGuid();
            await using (var reserve = new NpgsqlCommand("""
                insert into app.reuse_reservation(id,listing_id,offer_id,holder_user_id,seller_user_id,
                  status,expires_at,source,agreed_price,original_asking_price,reserved_quantity)
                values(@id,@listing,@offer,@buyer,@seller,'active',now()+interval '24 hours',
                  'accepted_offer',@price,@original,1)
                """, db, tx))
            {
                reserve.Parameters.AddWithValue("id", reservationId);
                reserve.Parameters.AddWithValue("listing", listingId); reserve.Parameters.AddWithValue("offer", latest.Id);
                reserve.Parameters.AddWithValue("buyer", thread.BuyerId); reserve.Parameters.AddWithValue("seller", thread.SellerId);
                reserve.Parameters.AddWithValue("price", latest.Amount); reserve.Parameters.AddWithValue("original", thread.AskingPrice);
                await reserve.ExecuteNonQueryAsync(ct);
            }
            await ReuseReservationEndpoints.Event(db, tx, reservationId, account.Id.Value,
                "created", null, null, "Accepted negotiated offer", ct);
            await using (var hold = new NpgsqlCommand("update app.reuse_listing set status='reserved',version=version+1,updated_at=now() where id=@listing and status='active' and availability='available' and version=@version", db, tx))
            {
                hold.Parameters.AddWithValue("listing", listingId); hold.Parameters.AddWithValue("version", listing.Version);
                if (await hold.ExecuteNonQueryAsync(ct) != 1) return Results.Conflict(new { error = "The item became unavailable." });
            }
        }
        await using (var update = new NpgsqlCommand("""
            update app.reuse_negotiation set status=@status,version=version+1,
              accepted_offer_id=@accepted,updated_at=now()
            where id=@id and version=@version and status='open'
            """, db, tx))
        {
            update.Parameters.AddWithValue("id", id); update.Parameters.AddWithValue("version", thread.Version);
            update.Parameters.AddWithValue("status", action is "countered" ? "open" : action);
            update.Parameters.AddWithValue("accepted", (object?)acceptedOfferId ?? DBNull.Value);
            if (await update.ExecuteNonQueryAsync(ct) != 1) return Results.Conflict(new { error = "The negotiation changed." });
        }
        await Event(db, tx, id, thread.Version + 1, account.Id!.Value, action,
            action == "countered" ? request.Amount : action == "accepted" ? latest.Amount : null, ct);
        var recipient = account.Id == thread.BuyerId ? thread.SellerId : thread.BuyerId;
        var type = action switch { "countered" => "offer_countered", "accepted" => "offer_accepted",
            "rejected" => "offer_rejected", _ => "offer_withdrawn" };
        await NotificationEndpoints.Add(db, tx, recipient, "reuse", type, action switch {
            "countered" => "Counteroffer received", "accepted" => "Offer accepted",
            "rejected" => "Offer rejected", _ => "Offer withdrawn" },
            $"Your RELAY negotiation for {listing.Title} changed.", "reuse_negotiation", id,
            $"/reuse/offers/{id}", $"reuse-offer-{action}:{id}:{thread.Version + 1}", ct);
        await tx.CommitAsync(ct);
        return Results.Ok(new { id, status = action is "countered" ? "open" : action,
            version = thread.Version + 1, agreedAmount = acceptedOfferId.HasValue ? latest.Amount : (decimal?)null });
    }

    private static async Task Event(NpgsqlConnection db, NpgsqlTransaction tx, Guid thread,
        int version, Guid actor, string action, decimal? amount, CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand("""
            insert into app.reuse_negotiation_event(negotiation_id,version,actor_user_id,action,amount)
            values(@thread,@version,@actor,@action,@amount)
            """, db, tx);
        cmd.Parameters.AddWithValue("thread", thread); cmd.Parameters.AddWithValue("version", version);
        cmd.Parameters.AddWithValue("actor", actor); cmd.Parameters.AddWithValue("action", action);
        cmd.Parameters.AddWithValue("amount", (object?)amount ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
