using System.Security.Claims;
using Npgsql;

namespace Conflumix.Api;

public static class ReuseReservationEndpoints
{
    private sealed record DirectRequest(Guid ListingId, int Quantity);
    private sealed record ActionRequest(int Version, string? Reason);
    private sealed record Hold(Guid Id,Guid ListingId,Guid BuyerId,Guid SellerId,string Status,
        DateTime ExpiresAt,int Version,int RenewalCount,Guid? OfferId,decimal Price,
        decimal OriginalPrice,int Quantity,string Source,string Title,bool HasOrder,bool Professional);

    public static IEndpointRouteBuilder MapReuseReservationEndpoints(this IEndpointRouteBuilder app)
    {
        var group=app.MapGroup("/api/reuse/reservations").RequireAuthorization().RequireRateLimiting("seller");
        group.MapGet("",List);
        group.MapGet("/{id:guid}",Get);
        group.MapPost("/direct",Direct);
        group.MapPost("/{id:guid}/renew",Renew);
        group.MapPost("/{id:guid}/cancel",Cancel);
        return app;
    }

    private static async Task<(Guid? Id,IResult? Error)> Account(ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase database,CancellationToken ct)
    {
        if(database.DataSource is null)return(null,Results.StatusCode(503));
        var profile=await profiles.EnsureAsync(principal,ct);
        return profile is {Status:"active"}?(profile.AccountId,null):(null,Results.Unauthorized());
    }

    private static async Task<Hold?> Read(NpgsqlConnection db,NpgsqlTransaction? tx,Guid id,Guid actor,
        bool lockRow,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand($"""
            SELECT r.id,r.listing_id,r.holder_user_id,r.seller_user_id,r.status,r.expires_at,
              r.version,r.renewal_count,r.offer_id,COALESCE(r.agreed_price,o.amount,l.asking_price),
              COALESCE(r.original_asking_price,n.asking_price_snapshot,l.asking_price),
              r.reserved_quantity,r.source,l.title,
              EXISTS(SELECT 1 FROM app.reuse_transaction t WHERE t.reservation_id=r.id),
              l.seller_profile_id IS NOT NULL
            FROM app.reuse_reservation r JOIN app.reuse_listing l ON l.id=r.listing_id
            LEFT JOIN app.reuse_offer o ON o.id=r.offer_id
            LEFT JOIN app.reuse_negotiation n ON n.id=o.negotiation_id
            WHERE r.id=@id AND (r.holder_user_id=@actor OR r.seller_user_id=@actor)
            {(lockRow?"FOR UPDATE OF r":"")}
            """,db,tx);
        cmd.Parameters.AddWithValue("id",id);cmd.Parameters.AddWithValue("actor",actor);
        await using var row=await cmd.ExecuteReaderAsync(ct);
        return await row.ReadAsync(ct)?new Hold(row.GetGuid(0),row.GetGuid(1),row.GetGuid(2),
            row.GetGuid(3),row.GetString(4),row.GetDateTime(5),row.GetInt32(6),row.GetInt32(7),
            row.IsDBNull(8)?null:row.GetGuid(8),row.GetDecimal(9),row.GetDecimal(10),
            row.GetInt32(11),row.GetString(12),row.GetString(13),row.GetBoolean(14),row.GetBoolean(15)):null;
    }

    private static object Describe(Hold hold,Guid actor)=>new {
        hold.Id,hold.ListingId,hold.Title,hold.Status,hold.Source,hold.Quantity,
        hold.Price,hold.OriginalPrice,hold.ExpiresAt,hold.Version,hold.RenewalCount,
        hold.OfferId,hold.HasOrder,canCheckout=hold.Professional,
        role=actor==hold.BuyerId?"buyer":"seller",
        canRenew=actor==hold.BuyerId&&hold.Status=="active"&&hold.ExpiresAt>DateTime.UtcNow
          &&hold.RenewalCount<1&&!hold.HasOrder,
        canCancel=hold.Status=="active"&&hold.ExpiresAt>DateTime.UtcNow&&!hold.HasOrder,
        proposedRenewedExpiry=hold.RenewalCount<1?hold.ExpiresAt.AddHours(24):(DateTime?)null,
        renewalLimit=1
    };

    private static async Task<IResult> Get(Guid id,ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase database,CancellationToken ct)
    {
        var actor=await Account(principal,profiles,database,ct);
        if(actor.Error is not null)return actor.Error;
        await using var db=await database.DataSource!.OpenObservedConnectionAsync(ct);
        var hold=await Read(db,null,id,actor.Id!.Value,false,ct);
        return hold is null?Results.NotFound():Results.Ok(Describe(hold,actor.Id.Value));
    }

    private static async Task<IResult> List(ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase database,CancellationToken ct)
    {
        var actor=await Account(principal,profiles,database,ct);
        if(actor.Error is not null)return actor.Error;
        await using var db=await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var cmd=new NpgsqlCommand("""
            SELECT id FROM app.reuse_reservation
            WHERE holder_user_id=@actor OR seller_user_id=@actor
            ORDER BY created_at DESC,id DESC LIMIT 50
            """,db);
        cmd.Parameters.AddWithValue("actor",actor.Id!.Value);
        var ids=new List<Guid>();
        await using(var rows=await cmd.ExecuteReaderAsync(ct))
            while(await rows.ReadAsync(ct))ids.Add(rows.GetGuid(0));
        var result=new List<object>();
        foreach(var id in ids)
        {
            var hold=await Read(db,null,id,actor.Id.Value,false,ct);
            if(hold is not null)result.Add(Describe(hold,actor.Id.Value));
        }
        await using var count=new NpgsqlCommand("SELECT count(*) FROM app.reuse_reservation r JOIN app.reuse_listing l ON l.id=r.listing_id WHERE r.seller_user_id=@seller AND l.seller_profile_id IS NOT NULL AND r.status='active' AND r.expires_at>now()",db);
        count.Parameters.AddWithValue("seller",actor.Id.Value);
        return Results.Ok(new {items=result,sellerActiveCount=Convert.ToInt64(await count.ExecuteScalarAsync(ct))});
    }

    private static async Task<IResult> Direct(DirectRequest request,ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase database,SafepaySandboxClient safepay,CancellationToken ct)
    {
        if(request.ListingId==Guid.Empty||request.Quantity is < 1 or > 100)
            return Results.BadRequest(new{error="Choose a valid RELAY item and quantity."});
        var actor=await Account(principal,profiles,database,ct);
        if(actor.Error is not null)return actor.Error;
        await using var db=await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx=await db.BeginTransactionAsync(ct);
        // Listing is locked first, as in offer acceptance, so only one buyer can
        // establish an exclusive commitment for this listing at a time.
        Guid sellerId;decimal price;int stock;
        await using(var cmd=new NpgsqlCommand("""
            SELECT seller.user_id,l.asking_price,l.quantity
            FROM app.reuse_listing l JOIN app.seller_profile seller ON seller.id=l.seller_profile_id
            JOIN app.seller_participation p ON p.seller_profile_id=seller.id
              AND p.mode='reuse' AND p.status='active'
            JOIN app.store s ON s.seller_profile_id=seller.id AND s.mode='reuse' AND s.status='active'
            WHERE l.id=@listing AND l.status IN ('active','reserved')
              AND l.availability='available' AND l.asking_price>0
            FOR UPDATE OF l
            """,db,tx))
        {
            cmd.Parameters.AddWithValue("listing",request.ListingId);
            await using var row=await cmd.ExecuteReaderAsync(ct);
            if(!await row.ReadAsync(ct))return Results.Conflict(new{error="This item is unavailable for direct purchase."});
            sellerId=row.GetGuid(0);price=row.GetDecimal(1);stock=row.GetInt32(2);
        }
        if(sellerId==actor.Id)return Results.BadRequest(new{error="You cannot buy your own item."});
        if(stock<request.Quantity)return Results.Conflict(new{error="The requested quantity is unavailable."});
        Guid? existingId=null;Guid existingBuyer=Guid.Empty;DateTime existingExpiry=DateTime.MinValue;
        await using(var cmd=new NpgsqlCommand("""
            SELECT id,holder_user_id,expires_at FROM app.reuse_reservation
            WHERE listing_id=@listing AND status='active' FOR UPDATE
            """,db,tx))
        {
            cmd.Parameters.AddWithValue("listing",request.ListingId);
            await using var row=await cmd.ExecuteReaderAsync(ct);
            if(await row.ReadAsync(ct)){existingId=row.GetGuid(0);existingBuyer=row.GetGuid(1);existingExpiry=row.GetDateTime(2);}
        }
        if(existingId is Guid prior)
        {
            if(existingExpiry<=DateTime.UtcNow)
                return Results.Conflict(new{error="An expired hold is being released. Refresh and try again shortly."});
            if(existingBuyer!=actor.Id)return Results.Conflict(new{error="Another buyer currently holds this item."});
            var hold=await Read(db,tx,prior,actor.Id!.Value,false,ct);
            return hold is null?Results.NotFound():Results.Ok(Describe(hold,actor.Id.Value));
        }
        if(!await ReuseCheckoutEndpoints.HasCommercialSetup(db,tx,request.ListingId,safepay.IsConfigured,ct))
            return Results.Conflict(new{error="This seller must configure delivery and COD or Safepay before direct purchase."});
        if(stock<request.Quantity)return Results.Conflict(new{error="The requested quantity is unavailable."});
        var id=Guid.NewGuid();
        await using(var cmd=new NpgsqlCommand("""
            INSERT INTO app.reuse_reservation(id,listing_id,holder_user_id,seller_user_id,
              status,expires_at,source,agreed_price,original_asking_price,reserved_quantity)
            VALUES(@id,@listing,@buyer,@seller,'active',now()+interval '24 hours',
              'direct',@price,@price,@qty)
            """,db,tx))
        {
            cmd.Parameters.AddWithValue("id",id);cmd.Parameters.AddWithValue("listing",request.ListingId);
            cmd.Parameters.AddWithValue("buyer",actor.Id!.Value);cmd.Parameters.AddWithValue("seller",sellerId);
            cmd.Parameters.AddWithValue("price",price);cmd.Parameters.AddWithValue("qty",request.Quantity);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        await using(var cmd=new NpgsqlCommand("""
            UPDATE app.reuse_listing SET status='reserved',version=version+1,updated_at=now()
            WHERE id=@listing AND status='active'
            """,db,tx))
        {cmd.Parameters.AddWithValue("listing",request.ListingId);
            if(await cmd.ExecuteNonQueryAsync(ct)!=1)return Results.Conflict(new{error="The item became unavailable."});}
        await Event(db,tx,id,actor.Id.Value,"created",null,null,null,ct);
        await NotificationEndpoints.Add(db,tx,sellerId,"reuse","reuse_reservation_created",
            "RELAY item reserved","A buyer began checkout for your RELAY item.","reuse_reservation",id,
            $"/dashboard/reuse/reservations/{id}",$"reuse-hold:{id}:seller:created",ct);
        await tx.CommitAsync(ct);
        var created=await Read(db,null,id,actor.Id.Value,false,ct);
        return Results.Created($"/api/reuse/reservations/{id}",Describe(created!,actor.Id.Value));
    }

    private static async Task<IResult> Renew(Guid id,ActionRequest request,ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase database,CancellationToken ct)
    {
        var actor=await Account(principal,profiles,database,ct);
        if(actor.Error is not null)return actor.Error;
        await using var db=await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx=await db.BeginTransactionAsync(ct);
        var hold=await Read(db,tx,id,actor.Id!.Value,true,ct);
        if(hold is null)return Results.NotFound();
        if(hold.BuyerId!=actor.Id)return Results.Forbid();
        if(hold.Version!=request.Version)return Results.Conflict(new{error="Reservation changed. Refresh before renewing."});
        if(hold.Status!="active"||hold.ExpiresAt<=DateTime.UtcNow||hold.RenewalCount>=1||hold.HasOrder)
            return Results.Conflict(new{error="This reservation cannot be renewed."});
        await using(var listing=new NpgsqlCommand("""
            SELECT 1 FROM app.reuse_listing WHERE id=@listing AND status='reserved'
              AND availability='available' FOR UPDATE
            """,db,tx))
        {listing.Parameters.AddWithValue("listing",hold.ListingId);
            if(await listing.ExecuteScalarAsync(ct) is null)return Results.Conflict(new{error="The listing is no longer reserved."});}
        await using(var cmd=new NpgsqlCommand("""
            UPDATE app.reuse_reservation SET expires_at=expires_at+interval '24 hours',
              renewal_count=renewal_count+1,version=version+1
            WHERE id=@id AND status='active' AND expires_at>now() AND renewal_count=0
              AND version=@version RETURNING expires_at
            """,db,tx))
        {cmd.Parameters.AddWithValue("id",id);cmd.Parameters.AddWithValue("version",request.Version);
            if(await cmd.ExecuteScalarAsync(ct) is not DateTime renewed)return Results.Conflict(new{error="Reservation changed."});
            await Event(db,tx,id,actor.Id.Value,"renewed",hold.ExpiresAt,renewed,null,ct);}
        await NotificationEndpoints.Add(db,tx,hold.SellerId,"reuse","reuse_reservation_renewed",
            "RELAY reservation renewed","The buyer extended their item hold once for 24 hours.",
            "reuse_reservation",id,$"/dashboard/reuse/reservations/{id}",
            $"reuse-hold:{id}:seller:renewed",ct);
        await tx.CommitAsync(ct);
        return Results.Ok(new{status="active",version=hold.Version+1,expiresAt=hold.ExpiresAt.AddHours(24),renewalCount=1});
    }

    private static async Task<IResult> Cancel(Guid id,ActionRequest request,ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase database,CancellationToken ct)
    {
        if(string.IsNullOrWhiteSpace(request.Reason)||request.Reason.Trim().Length is < 5 or > 500)
            return Results.BadRequest(new{error="Explain the cancellation in 5–500 characters."});
        var actor=await Account(principal,profiles,database,ct);
        if(actor.Error is not null)return actor.Error;
        await using var db=await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx=await db.BeginTransactionAsync(ct);
        var hold=await Read(db,tx,id,actor.Id!.Value,true,ct);
        if(hold is null)return Results.NotFound();
        if(hold.Version!=request.Version)return Results.Conflict(new{error="Reservation changed. Refresh before cancelling."});
        if(hold.Status!="active"||hold.ExpiresAt<=DateTime.UtcNow||hold.HasOrder)
            return Results.Conflict(new{error="This reservation cannot be cancelled here. Use the order cancellation flow if an order exists."});
        await using(var cmd=new NpgsqlCommand("""
            UPDATE app.reuse_reservation SET status='cancelled',released_at=now(),
              release_reason=@reason,cancelled_by=@actor,cancelled_reason=@reason,version=version+1
            WHERE id=@id AND status='active' AND expires_at>now() AND version=@version
            """,db,tx))
        {cmd.Parameters.AddWithValue("id",id);cmd.Parameters.AddWithValue("version",request.Version);
            cmd.Parameters.AddWithValue("actor",actor.Id.Value);cmd.Parameters.AddWithValue("reason",request.Reason.Trim());
            if(await cmd.ExecuteNonQueryAsync(ct)!=1)return Results.Conflict(new{error="Reservation changed."});}
        await using(var cmd=new NpgsqlCommand("""
            UPDATE app.reuse_listing SET status='active',version=version+1,updated_at=now()
            WHERE id=@listing AND status='reserved'
            """,db,tx))
        {cmd.Parameters.AddWithValue("listing",hold.ListingId);
            if(await cmd.ExecuteNonQueryAsync(ct)!=1)return Results.Conflict(new{error="The listing state changed."});}
        await Event(db,tx,id,actor.Id.Value,"cancelled",hold.ExpiresAt,null,request.Reason.Trim(),ct);
        var recipient=actor.Id==hold.BuyerId?hold.SellerId:hold.BuyerId;
        await NotificationEndpoints.Add(db,tx,recipient,"reuse","reuse_reservation_cancelled",
            "RELAY reservation cancelled","The item hold ended; review the reservation history.",
            "reuse_reservation",id,$"/reuse/reservations/{id}",
            $"reuse-hold:{id}:{recipient}:cancelled",ct);
        await tx.CommitAsync(ct);
        return Results.Ok(new{status="cancelled",version=hold.Version+1});
    }

    internal static async Task Event(NpgsqlConnection db,NpgsqlTransaction tx,Guid id,Guid? actor,
        string action,DateTime? oldExpiry,DateTime? newExpiry,string? reason,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand("""
            INSERT INTO app.reuse_reservation_event
              (reservation_id,actor_user_id,action,old_expires_at,new_expires_at,reason)
            VALUES(@id,@actor,@action,@old,@new,@reason)
            """,db,tx);
        cmd.Parameters.AddWithValue("id",id);cmd.Parameters.AddWithValue("actor",(object?)actor??DBNull.Value);
        cmd.Parameters.AddWithValue("action",action);cmd.Parameters.AddWithValue("old",(object?)oldExpiry??DBNull.Value);
        cmd.Parameters.AddWithValue("new",(object?)newExpiry??DBNull.Value);
        cmd.Parameters.AddWithValue("reason",(object?)reason??DBNull.Value);
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
