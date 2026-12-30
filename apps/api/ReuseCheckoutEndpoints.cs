using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Npgsql;
using NpgsqlTypes;

namespace Conflumix.Api;

public static class ReuseCheckoutEndpoints
{
    private sealed record PlaceOrder(Guid CheckoutKey,Guid ReservationId,Guid ListingId,int Quantity,decimal ExpectedTotal,
        string Fulfillment,string PaymentMethod,int ShippingVersion,string RecipientName,
        string ContactEmail,string ContactPhone,string? AddressLine1,string? Area,
        string? City,string? Province,string? Country,string? PostalCode,
        string? Landmark,string? DeliveryInstructions,Guid? HavenSponsorshipId=null);
    private sealed record Item(Guid ReservationId,Guid ListingId,Guid BuyerId,Guid SellerId,
        Guid StoreId,string Title,string Condition,string Status,string Availability,
        decimal Price,decimal OriginalPrice,int Quantity,int Stock,DateTime ExpiresAt,
        string[] HandoverMethods,string[] PaymentMethods);

    public static IEndpointRouteBuilder MapReuseCheckoutEndpoints(this IEndpointRouteBuilder app)
    {
        var group=app.MapGroup("/api/reuse/checkout").RequireAuthorization().RequireRateLimiting("seller");
        group.MapGet("/quote",Quote);
        group.MapPost("/orders",Create);
        return app;
    }

    private static async Task<(Guid? Id,IResult? Error)> Buyer(ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase database,CancellationToken ct)
    {
        if(database.DataSource is null)return(null,Results.StatusCode(503));
        var profile=await profiles.EnsureAsync(principal,ct);
        return profile is {Status:"active"}?(profile.AccountId,null):(null,Results.Unauthorized());
    }

    private static async Task<Item?> Load(NpgsqlConnection db,NpgsqlTransaction? tx,
        Guid reservationId,Guid buyer,bool locked,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand($"""
            SELECT r.id,l.id,r.holder_user_id,r.seller_user_id,s.id,l.title,l.condition,
              l.status,l.availability,COALESCE(r.agreed_price,o.amount,l.asking_price),
              COALESCE(r.original_asking_price,n.asking_price_snapshot,l.asking_price),
              r.reserved_quantity,l.quantity,r.expires_at,l.handover_methods,l.payment_methods
            FROM app.reuse_reservation r JOIN app.reuse_listing l ON l.id=r.listing_id
            JOIN app.seller_profile seller ON seller.id=l.seller_profile_id
            JOIN app.seller_participation p ON p.seller_profile_id=seller.id
              AND p.mode='reuse' AND p.status='active'
            JOIN app.store s ON s.seller_profile_id=seller.id
              AND s.mode='reuse' AND s.status='active'
            LEFT JOIN app.reuse_offer o ON o.id=r.offer_id
            LEFT JOIN app.reuse_negotiation n ON n.id=o.negotiation_id
            WHERE r.id=@reservation AND r.holder_user_id=@buyer AND r.status='active'
              AND seller.user_id=r.seller_user_id
            {(locked?"FOR UPDATE OF r,l":"")}
            """,db,tx);
        cmd.Parameters.AddWithValue("reservation",reservationId);
        cmd.Parameters.AddWithValue("buyer",buyer);
        await using var row=await cmd.ExecuteReaderAsync(ct);
        return await row.ReadAsync(ct)?new Item(row.GetGuid(0),row.GetGuid(1),row.GetGuid(2),
            row.GetGuid(3),row.GetGuid(4),row.GetString(5),row.GetString(6),row.GetString(7),
            row.GetString(8),row.GetDecimal(9),row.GetDecimal(10),row.GetInt32(11),
            row.GetInt32(12),row.GetDateTime(13),row.GetFieldValue<string[]>(14),
            row.GetFieldValue<string[]>(15)):null;
    }

    private static bool Eligible(Item item)=>item.ExpiresAt>DateTime.UtcNow &&
        item.Status=="reserved" && item.Availability=="available" &&
        item.Price>0 && item.Quantity>0 && item.Stock>=item.Quantity;

    private static async Task<Item?> LoadDirect(NpgsqlConnection db,NpgsqlTransaction? tx,
        Guid listingId,Guid buyer,int quantity,bool locked,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand($"""
            SELECT l.id,seller.user_id,s.id,l.title,l.condition,l.status,l.availability,
              l.asking_price,l.quantity,l.handover_methods,l.payment_methods
            FROM app.reuse_listing l JOIN app.seller_profile seller ON seller.id=l.seller_profile_id
            JOIN app.seller_participation p ON p.seller_profile_id=seller.id
              AND p.mode='reuse' AND p.status='active'
            JOIN app.store s ON s.seller_profile_id=seller.id AND s.mode='reuse' AND s.status='active'
            WHERE l.id=@listing AND l.status='active' AND l.availability='available'
              AND l.quantity>=@quantity AND l.asking_price>0 AND seller.user_id<>@buyer
              AND NOT EXISTS(SELECT 1 FROM app.reuse_reservation r
                WHERE r.listing_id=l.id AND r.status='active' AND r.expires_at>now())
            {(locked?"FOR UPDATE OF l":"")}
            """,db,tx);
        cmd.Parameters.AddWithValue("listing",listingId);cmd.Parameters.AddWithValue("buyer",buyer);
        cmd.Parameters.AddWithValue("quantity",quantity);
        await using var row=await cmd.ExecuteReaderAsync(ct);
        return await row.ReadAsync(ct)?new Item(Guid.Empty,row.GetGuid(0),buyer,row.GetGuid(1),
            row.GetGuid(2),row.GetString(3),row.GetString(4),row.GetString(5),row.GetString(6),
            row.GetDecimal(7),row.GetDecimal(7),quantity,row.GetInt32(8),DateTime.MaxValue,
            row.GetFieldValue<string[]>(9),row.GetFieldValue<string[]>(10)):null;
    }

    private static bool DirectEligible(Item item)=>item.Status=="active" &&
        item.Availability=="available" && item.Stock>0 && item.Price>0;

    internal static async Task<bool> HasCommercialSetup(NpgsqlConnection db,NpgsqlTransaction tx,
        Guid listingId,bool safepayReady,CancellationToken ct)
    {
        await using var command=new NpgsqlCommand("""
            select exists(select 1 from app.reuse_listing l
              join app.seller_profile seller on seller.id=l.seller_profile_id
              join app.seller_participation participation on participation.seller_profile_id=seller.id
                and participation.mode='reuse' and participation.status='active'
              join app.store store on store.seller_profile_id=seller.id
                and store.mode='reuse' and store.status='active'
              join app.store_shipping_policy policy on policy.store_id=store.id
              where l.id=@listing and 'delivery'=any(l.handover_methods)
                and ('cod'=any(l.payment_methods) or (@safepay and 'safepay'=any(l.payment_methods))))
            """,db,tx);
        command.Parameters.AddWithValue("listing",listingId);
        command.Parameters.AddWithValue("safepay",safepayReady);
        return await command.ExecuteScalarAsync(ct) is true;
    }

    private static async Task<(TroveShippingCalculator.Terms? Shipping,string? Error)> Shipping(
        NpgsqlConnection db,NpgsqlTransaction? tx,Item item,string fulfillment,string? city,CancellationToken ct)
    {
        if(fulfillment!="delivery"||!item.HandoverMethods.Contains("delivery"))
            return(null,"This listing needs seller delivery and payment setup before checkout.");
        var policy=await TroveShippingCalculator.ForStore(db,tx,item.StoreId,city,ct);
        if(policy is null)return(null,"This seller has not configured delivery.");
        if(!policy.DestinationSupported)return(policy,policy.Warning??"This city is outside delivery coverage.");
        return(policy,null);
    }

    private static string[] PaymentMethods(Item item,string fulfillment,bool safepayReady)
    {
        var methods=new List<string>();
        if(fulfillment=="delivery"&&item.PaymentMethods.Contains("cod"))methods.Add("cod");
        if(fulfillment=="delivery"&&item.PaymentMethods.Contains("safepay")&&safepayReady)
            methods.Add("safepay_sandbox");
        return [..methods];
    }

    private static async Task<IResult> Quote(Guid? reservationId,Guid? listingId,int? quantity,string? city,string? fulfillment,
        ClaimsPrincipal principal,ProfileStore profiles,ConflumixDatabase database,
        SafepaySandboxClient safepay,CancellationToken ct)
    {
        if(!string.IsNullOrEmpty(fulfillment)&&fulfillment!="delivery")
            return Results.BadRequest(new{error="Professional RELAY checkout uses seller delivery."});
        var buyer=await Buyer(principal,profiles,database,ct);
        if(buyer.Error is not null)return buyer.Error;
        await using var db=await database.DataSource!.OpenObservedConnectionAsync(ct);
        if((reservationId is null)==(listingId is null)||quantity is < 1 or > 100)
            return Results.BadRequest(new{error="Choose a listing or reservation and valid quantity."});
        var direct=listingId is not null;
        var item=direct?await LoadDirect(db,null,listingId!.Value,buyer.Id!.Value,quantity??1,false,ct):
            await Load(db,null,reservationId!.Value,buyer.Id!.Value,false,ct);
        if(item is null)return Results.NotFound();
        var selected="delivery";
        var shipping=await Shipping(db,null,item,selected,city?.Trim(),ct);
        var charge=selected=="delivery"?shipping.Shipping?.Charge??0:0;
        var methods=PaymentMethods(item,selected,safepay.IsConfigured);
        var available=direct?DirectEligible(item):Eligible(item);
        var eligible=available&&shipping.Error is null&&methods.Length>0;
        if(eligible) await ReuseEngagementEndpoints.RecordAsync(db,null,item.ListingId,buyer.Id!.Value,"checkout_start",ct);
        return Results.Ok(new {item.ReservationId,item.ListingId,item.Title,item.Condition,
            item.Quantity,price=item.Price,originalAskingPrice=item.OriginalPrice,
            expiresAt=direct?(DateTime?)null:item.ExpiresAt,fulfillment=selected,availableFulfillmentMethods=
                item.HandoverMethods.Contains("delivery")?["delivery"]:Array.Empty<string>(),
            deliveryCharge=charge,
            total=item.Price*item.Quantity+charge,currency="PKR",eligible,
            warning=!available?"This item is no longer available.":
                shipping.Error??(methods.Length==0?
                    "The seller has not enabled a payment method compatible with this fulfillment option.":null),
            shippingVersion=selected=="delivery"?shipping.Shipping?.Version??0:0,
            deliveryMethod=selected=="delivery"?shipping.Shipping?.Method:"local_collection",
            processingMinDays=shipping.Shipping?.ProcessingMin,
            processingMaxDays=shipping.Shipping?.ProcessingMax,
            transitMinDays=shipping.Shipping?.TransitMin,
            transitMaxDays=shipping.Shipping?.TransitMax,paymentMethods=methods});
    }

    private static bool ValidContact(PlaceOrder x)
    {
        var phone=x.ContactPhone;
        if(string.IsNullOrWhiteSpace(phone)||string.IsNullOrWhiteSpace(x.RecipientName)||
           string.IsNullOrWhiteSpace(x.ContactEmail))return false;
        if(
           x.RecipientName.Trim().Length is < 2 or > 120||
           phone.Trim().Length is < 10 or > 24||
           x.ContactEmail?.Trim().Length is < 5 or > 254||
           !System.Net.Mail.MailAddress.TryCreate(x.ContactEmail,out var mail)||
           mail.Address!=x.ContactEmail.Trim()||
           phone.Count(char.IsDigit) is < 10 or > 15||
           !phone.All(c=>char.IsDigit(c)||c is '+' or '-' or ' ' or '(' or ')'))return false;
        if(x.Fulfillment=="local_collection")return true;
        return x.AddressLine1?.Trim().Length is >=4 and <=160 &&
            x.Area?.Trim().Length is >=2 and <=120 && x.City?.Trim().Length is >=2 and <=100 &&
            x.Province is "Punjab" or "Sindh" or "Khyber Pakhtunkhwa" or "Balochistan" or
              "Islamabad Capital Territory" or "Azad Jammu and Kashmir" or "Gilgit-Baltistan" &&
            string.Equals(x.Country?.Trim(),"Pakistan",StringComparison.OrdinalIgnoreCase) &&
            (x.PostalCode is null||x.PostalCode.Length<=20) &&
            (x.Landmark is null||x.Landmark.Length<=160) &&
            (x.DeliveryInstructions is null||x.DeliveryInstructions.Length<=500);
    }

    private static async Task<IResult> Create(PlaceOrder request,ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase database,SafepaySandboxClient safepay,CancellationToken ct)
    {
        var sponsored=request.HavenSponsorshipId is Guid sid?await HavenContributionEndpoints.PrepareSponsorship(sid,principal,profiles,database,ct):null;
        if(request.HavenSponsorshipId.HasValue){
            if(sponsored is null||sponsored.Mode!="reuse"||request.PaymentMethod!="safepay_sandbox"||request.ReservationId!=Guid.Empty)return Results.Conflict(new{error="Approved recipient sponsorship consent is required."});
            request=request with{ListingId=sponsored.ListingId,Quantity=sponsored.Quantity,Fulfillment="delivery",RecipientName=sponsored.Value("recipientName"),ContactEmail=sponsored.Value("email"),ContactPhone=sponsored.Value("phone"),AddressLine1=sponsored.Value("line1"),Area=sponsored.Value("area"),City=sponsored.Value("city"),Province=sponsored.Value("province"),Country=sponsored.Value("country"),PostalCode=sponsored.Value("postalCode"),Landmark=sponsored.Value("landmark"),DeliveryInstructions=sponsored.Value("instructions")};
        }
        if(request.CheckoutKey==Guid.Empty||(request.ReservationId==Guid.Empty)==(request.ListingId==Guid.Empty)||
            (request.ListingId!=Guid.Empty&&request.Quantity is < 1 or > 100)||
            request.Fulfillment!="delivery"||
            request.PaymentMethod is not ("cod" or "safepay_sandbox")||
            request.ExpectedTotal<=0||request.ExpectedTotal>long.MaxValue/100m||
            request.ExpectedTotal*100m!=decimal.Truncate(request.ExpectedTotal*100m)||
            request.ShippingVersion<0||!ValidContact(request))
            return Results.BadRequest(new{error="Complete the purchase and contact details."});
        if(request.PaymentMethod=="safepay_sandbox"&&!safepay.IsConfigured)
            return Results.StatusCode(503);
        var buyer=await Buyer(principal,profiles,database,ct);
        if(buyer.Error is not null)return buyer.Error;
        var buyerId=buyer.Id!.Value;
        var digest=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            JsonSerializer.Serialize(request)))).ToLowerInvariant();
        await using var db=await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx=await db.BeginTransactionAsync(System.Data.IsolationLevel.Serializable,ct);
        try
        {
            await using(var prior=new NpgsqlCommand("""
                SELECT id,total,checkout_digest,payment_method FROM app.reuse_transaction
                WHERE buyer_user_id=@buyer AND checkout_key=@key
                """,db,tx))
            {
                prior.Parameters.AddWithValue("buyer",buyerId);prior.Parameters.AddWithValue("key",request.CheckoutKey);
                await using var row=await prior.ExecuteReaderAsync(ct);
                if(await row.ReadAsync(ct))
                    return row.GetString(2)==digest?Results.Ok(new{orderId=row.GetGuid(0),
                        total=row.GetDecimal(1),paymentMethod=row.GetString(3),alreadyCreated=true}):
                        Results.Conflict(new{error="Checkout key already used with different details."});
            }
            var direct=request.ListingId!=Guid.Empty;
            var item=direct?await LoadDirect(db,tx,request.ListingId,buyerId,request.Quantity,true,ct):
                await Load(db,tx,request.ReservationId,buyerId,true,ct);
            if(item is null||!(direct?DirectEligible(item):Eligible(item)))
                return Results.Conflict(new{error="The item or reservation became unavailable."});
            if(sponsored is not null&&!await HavenContributionEndpoints.ValidateSponsorship(db,tx,sponsored,buyerId,ct))return Results.Conflict(new{error="Sponsorship requirements changed. Review the current quote."});
            var shipping=await Shipping(db,tx,item,request.Fulfillment,request.City?.Trim(),ct);
            if(shipping.Error is not null)return Results.Conflict(new{error=shipping.Error});
            if(request.Fulfillment=="delivery"&&shipping.Shipping?.Version!=request.ShippingVersion)
                return Results.Conflict(new{error="Delivery settings changed. Review the current quote."});
            if(request.Fulfillment=="local_collection"&&request.ShippingVersion!=0)
                return Results.Conflict(new{error="Review the local collection quote."});
            if(!PaymentMethods(item,request.Fulfillment,safepay.IsConfigured).Contains(request.PaymentMethod))
                return Results.Conflict(new{error="This payment option is not currently available."});
            var deliveryCharge=request.Fulfillment=="delivery"?shipping.Shipping!.Charge:0m;
            var total=item.Price*item.Quantity+deliveryCharge;
            if(total>999999999999.99m||total>long.MaxValue/100m)
                return Results.Conflict(new{error="The order total exceeds the supported amount."});
            if(total!=request.ExpectedTotal||total*100m!=decimal.Truncate(total*100m))
                return Results.Conflict(new{error="The total changed. Review and confirm the new quote.",total});
            if(direct)
            {
                var holdId=Guid.NewGuid();
                DateTime holdExpiry;
                await using(var holdInsert=new NpgsqlCommand("""
                    INSERT INTO app.reuse_reservation(id,listing_id,holder_user_id,seller_user_id,
                      status,expires_at,source,agreed_price,original_asking_price,reserved_quantity)
                    VALUES(@id,@listing,@buyer,@seller,'active',now()+interval '24 hours',
                      'direct',@price,@price,@quantity)
                    RETURNING expires_at
                    """,db,tx))
                {holdInsert.Parameters.AddWithValue("id",holdId);holdInsert.Parameters.AddWithValue("listing",item.ListingId);
                    holdInsert.Parameters.AddWithValue("buyer",buyerId);holdInsert.Parameters.AddWithValue("seller",item.SellerId);
                    holdInsert.Parameters.AddWithValue("price",item.Price);
                    holdInsert.Parameters.AddWithValue("quantity",item.Quantity);
                    holdExpiry=(DateTime)(await holdInsert.ExecuteScalarAsync(ct))!;}
                await using(var mark=new NpgsqlCommand("""
                    UPDATE app.reuse_listing SET status='reserved',version=version+1,updated_at=now()
                    WHERE id=@listing AND status='active' AND availability='available'
                    """,db,tx))
                {mark.Parameters.AddWithValue("listing",item.ListingId);
                    if(await mark.ExecuteNonQueryAsync(ct)!=1)return Results.Conflict(new{error="The item changed."});}
                await ReuseReservationEndpoints.Event(db,tx,holdId,buyerId,
                    "created",null,holdExpiry,"Created during confirmed checkout",ct);
                item=item with {ReservationId=holdId,Status="reserved",ExpiresAt=holdExpiry};
            }
            var orderId=Guid.NewGuid();var paymentId=Guid.NewGuid();
            var reference=$"RLY-{DateTime.UtcNow:yyyyMMdd}-{orderId.ToString("N")[..10].ToUpperInvariant()}";
            var digital=request.PaymentMethod=="safepay_sandbox";
            var estimate=request.Fulfillment=="delivery"&&!digital?
                TroveShippingCalculator.Estimate(DateTime.UtcNow,shipping.Shipping!):
                ((DateOnly From,DateOnly To)?)null;
            var address=request.Fulfillment=="delivery"?JsonSerializer.Serialize(new {
                line1=request.AddressLine1?.Trim(),area=request.Area?.Trim(),city=request.City?.Trim(),
                province=request.Province,country="Pakistan",postalCode=request.PostalCode?.Trim(),
                landmark=request.Landmark?.Trim(),instructions=request.DeliveryInstructions?.Trim()
            }):null;
            await using(var order=new NpgsqlCommand("""
                INSERT INTO app.reuse_transaction
                  (id,reference,listing_id,reservation_id,offer_id,buyer_user_id,seller_user_id,
                   store_id,agreed_price,original_asking_price,title_snapshot,condition_snapshot,
                   quantity,status,payment_state,payment_method,delivery_method,delivery_charge,total,
                   checkout_key,checkout_digest,address_snapshot,recipient_name_snapshot,
                   contact_email_snapshot,contact_phone_snapshot,processing_min_days_snapshot,
                   processing_max_days_snapshot,transit_min_days_snapshot,transit_max_days_snapshot,
                   original_delivery_from,original_delivery_to)
                SELECT @id,@reference,@listing,@reservation,r.offer_id,@buyer,@seller,@store,
                  @price,@original,@title,@condition,@qty,@status,@payment_state,@payment_method,
                  @delivery_method,@charge,@total,@key,@digest,@address,@recipient,@email,@phone,
                  @pmin,@pmax,@tmin,@tmax,@from,@to
                FROM app.reuse_reservation r WHERE r.id=@reservation
                """,db,tx))
            {
                order.Parameters.AddWithValue("id",orderId);order.Parameters.AddWithValue("reference",reference);
                order.Parameters.AddWithValue("listing",item.ListingId);order.Parameters.AddWithValue("reservation",item.ReservationId);
                order.Parameters.AddWithValue("buyer",buyerId);order.Parameters.AddWithValue("seller",item.SellerId);
                order.Parameters.AddWithValue("store",item.StoreId);order.Parameters.AddWithValue("price",item.Price);
                order.Parameters.AddWithValue("original",item.OriginalPrice);order.Parameters.AddWithValue("title",item.Title);
                order.Parameters.AddWithValue("condition",item.Condition);order.Parameters.AddWithValue("qty",item.Quantity);
                order.Parameters.AddWithValue("status",digital?"pending":"purchased");
                order.Parameters.AddWithValue("payment_state",digital?"pending_sandbox":"not_collected");
                order.Parameters.AddWithValue("payment_method",request.PaymentMethod);
                order.Parameters.AddWithValue("delivery_method",request.Fulfillment=="delivery"?shipping.Shipping!.Method:"local_collection");
                order.Parameters.AddWithValue("charge",deliveryCharge);order.Parameters.AddWithValue("total",total);
                order.Parameters.AddWithValue("key",request.CheckoutKey);order.Parameters.AddWithValue("digest",digest);
                order.Parameters.Add("address",NpgsqlDbType.Jsonb).Value=(object?)address??DBNull.Value;
                order.Parameters.AddWithValue("recipient",request.RecipientName.Trim());
                order.Parameters.AddWithValue("email",request.ContactEmail.Trim());
                order.Parameters.AddWithValue("phone",request.ContactPhone.Trim());
                order.Parameters.AddWithValue("pmin",(object?)shipping.Shipping?.ProcessingMin??DBNull.Value);
                order.Parameters.AddWithValue("pmax",(object?)shipping.Shipping?.ProcessingMax??DBNull.Value);
                order.Parameters.AddWithValue("tmin",(object?)shipping.Shipping?.TransitMin??DBNull.Value);
                order.Parameters.AddWithValue("tmax",(object?)shipping.Shipping?.TransitMax??DBNull.Value);
                order.Parameters.AddWithValue("from",(object?)estimate?.From??DBNull.Value);
                order.Parameters.AddWithValue("to",(object?)estimate?.To??DBNull.Value);
                if(await order.ExecuteNonQueryAsync(ct)!=1)return Results.Conflict(new{error="Reservation changed."});
            }
            await using(var stock=new NpgsqlCommand("""
                UPDATE app.reuse_listing SET quantity=quantity-@qty,
                  status=CASE WHEN quantity=@qty THEN @depleted ELSE 'active' END,
                  version=version+1,updated_at=now()
                WHERE id=@listing AND status='reserved' AND availability='available' AND quantity>=@qty
                """,db,tx))
            {stock.Parameters.AddWithValue("qty",item.Quantity);stock.Parameters.AddWithValue("listing",item.ListingId);
                stock.Parameters.AddWithValue("depleted",digital?"reserved":"sold");
                if(await stock.ExecuteNonQueryAsync(ct)!=1)return Results.Conflict(new{error="Item stock changed."});}
            await using(var hold=new NpgsqlCommand("""
                UPDATE app.reuse_reservation SET status='completed',released_at=now(),
                  release_reason='Checkout order created',version=version+1
                WHERE id=@id AND status='active' AND expires_at>now()
                """,db,tx))
            {hold.Parameters.AddWithValue("id",item.ReservationId);
                if(await hold.ExecuteNonQueryAsync(ct)!=1)return Results.Conflict(new{error="Reservation expired."});}
            await ReuseReservationEndpoints.Event(db,tx,item.ReservationId,buyerId,
                "completed",item.ExpiresAt,null,"Checkout order created",ct);
            await using(var payment=new NpgsqlCommand("""
                INSERT INTO app.payment(id,mode,subject_type,subject_id,payer_user_id,method,state,amount_minor)
                VALUES(@id,'reuse','reuse_transaction',@order,@buyer,@method,@state,@amount)
                """,db,tx))
            {payment.Parameters.AddWithValue("id",paymentId);payment.Parameters.AddWithValue("order",orderId);
                payment.Parameters.AddWithValue("buyer",buyerId);payment.Parameters.AddWithValue("method",request.PaymentMethod);
                payment.Parameters.AddWithValue("state",digital?"pending_sandbox":"not_collected");
                payment.Parameters.AddWithValue("amount",decimal.ToInt64(total*100m));
                await payment.ExecuteNonQueryAsync(ct);}
            if(digital)
            {
                await using var attempt=new NpgsqlCommand("""
                    INSERT INTO app.payment_attempt(payment_id,reuse_transaction_id,amount_minor,expires_at)
                    VALUES(@payment,@order,@amount,now()+interval '2 hours')
                    """,db,tx);
                attempt.Parameters.AddWithValue("payment",paymentId);attempt.Parameters.AddWithValue("order",orderId);
                attempt.Parameters.AddWithValue("amount",decimal.ToInt64(total*100m));
                await attempt.ExecuteNonQueryAsync(ct);
            }
            if(request.Fulfillment=="local_collection")
            {
                await using var handover=new NpgsqlCommand("""
                    INSERT INTO app.reuse_handover(transaction_id,method)
                    VALUES(@order,'local_collection');
                    INSERT INTO app.reuse_inspection(transaction_id) VALUES(@order);
                    """,db,tx);
                handover.Parameters.AddWithValue("order",orderId);await handover.ExecuteNonQueryAsync(ct);
            }
            else if(!digital && estimate is not null)
                await CreateShipment(db,tx,orderId,buyerId,shipping.Shipping!,estimate.Value,ct);
            await using(var history=new NpgsqlCommand("""
                INSERT INTO app.reuse_transaction_event(transaction_id,to_status,actor_user_id,note)
                VALUES(@id,@status,@buyer,'Buyer confirmed checkout')
                """,db,tx))
            {history.Parameters.AddWithValue("id",orderId);history.Parameters.AddWithValue("buyer",buyerId);
                history.Parameters.AddWithValue("status",digital?"pending":"purchased");
                await history.ExecuteNonQueryAsync(ct);}
            await NotificationEndpoints.Add(db,tx,item.SellerId,"reuse","reuse_order_placed",
                "New RELAY order",$"Order {reference} was placed for your item.","reuse_transaction",orderId,
                $"/dashboard/reuse/orders/{orderId}",$"reuse-order:{orderId}:seller:placed",ct);
            await NotificationEndpoints.Add(db,tx,buyerId,"reuse","reuse_order_placed",
                "RELAY order placed",$"Order {reference} was recorded. Payment and fulfillment are separate.",
                "reuse_transaction",orderId,$"/account/reuse/orders/{orderId}",
                $"reuse-order:{orderId}:buyer:placed",ct);
            if(sponsored is null){
            await using(var cart=new NpgsqlCommand("""
                DELETE FROM app.cart_item ci USING app.cart c
                WHERE ci.cart_id=c.id AND c.buyer_user_id=@buyer AND c.status='active'
                  AND ci.reuse_listing_id=@listing
                """,db,tx))
            {cart.Parameters.AddWithValue("buyer",buyerId);cart.Parameters.AddWithValue("listing",item.ListingId);
                await cart.ExecuteNonQueryAsync(ct);}
            }
            if(sponsored is not null)await HavenContributionEndpoints.AttachSponsorship(db,tx,sponsored,buyerId,orderId,ct);
            await tx.CommitAsync(ct);
            if(digital)
            {
                try
                {
                    var tracker=await safepay.StartAsync(orderId,decimal.ToInt64(total*100m),ct);
                    await using var saved=new NpgsqlCommand("""
                        UPDATE app.payment_attempt SET tracker_token=@tracker,state='pending'
                        WHERE reuse_transaction_id=@order AND state='initializing'
                        """,db);
                    saved.Parameters.AddWithValue("tracker",tracker);saved.Parameters.AddWithValue("order",orderId);
                    if(await saved.ExecuteNonQueryAsync(ct)!=1)return Results.Problem("Payment session needs reconciliation.",statusCode:503);
                    string? checkoutUrl;
                    try{checkoutUrl=await safepay.ResumeAsync(orderId,tracker,"reuse",ct);}
                    catch(Exception error) when(error is HttpRequestException or TaskCanceledException or
                        InvalidOperationException or JsonException){checkoutUrl=null;}
                    return Results.Created($"/api/reuse/orders/{orderId}",new{orderId,reference,total,
                        paymentMethod=request.PaymentMethod,paymentState="pending_sandbox",checkoutUrl});
                }
                catch(Exception error) when(error is HttpRequestException or TaskCanceledException or
                    InvalidOperationException or JsonException)
                {
                    await using var uncertain=new NpgsqlCommand("""
                        UPDATE app.payment_attempt SET state='reconciliation_required',failure_code='setup_uncertain'
                        WHERE reuse_transaction_id=@order AND state='initializing';
                        UPDATE app.reuse_transaction SET payment_state='reconciliation_required',updated_at=now()
                        WHERE id=@order AND payment_state='pending_sandbox';
                        UPDATE app.payment SET state='reconciliation_required',updated_at=now()
                        WHERE id=@payment AND state='pending_sandbox';
                        """,db);
                    uncertain.Parameters.AddWithValue("order",orderId);uncertain.Parameters.AddWithValue("payment",paymentId);
                    await uncertain.ExecuteNonQueryAsync(ct);
                    return Results.Problem("Payment setup is uncertain. The order is held for reconciliation.",statusCode:503);
                }
            }
            return Results.Created($"/api/reuse/orders/{orderId}",new{orderId,reference,total,
                paymentMethod=request.PaymentMethod,paymentState="not_collected"});
        }
        catch(PostgresException error) when(error.SqlState is "40001" or "23505" or "40P01" or "23514" or "42501")
        {
            return Results.Conflict(new{error="Checkout changed or was submitted concurrently. Refresh your orders."});
        }
    }

    internal static async Task<object?> SponsorQuote(NpgsqlConnection c,NpgsqlTransaction tx,HavenCheckoutContext sponsor,Guid buyer,CancellationToken ct){
        var item=await LoadDirect(c,tx,sponsor.ListingId,buyer,sponsor.Quantity,false,ct);if(item is null||!DirectEligible(item)||!PaymentMethods(item,"delivery",true).Contains("safepay_sandbox"))return null;var shipping=await Shipping(c,tx,item,"delivery",sponsor.Value("city"),ct);if(shipping.Error is not null||shipping.Shipping is null)return null;
        return new{sponsorshipId=sponsor.Id,mode="reuse",listingId=item.ListingId,quantity=item.Quantity,title=item.Title,merchandise=item.Price*item.Quantity,deliveryCharge=shipping.Shipping.Charge,total=item.Price*item.Quantity+shipping.Shipping.Charge,shippingVersion=shipping.Shipping.Version,city=sponsor.Value("city"),currency="PKR",beneficiary="recipient organization",terms="Existing professional RELAY checkout. The organization is beneficiary; no personal ownership transfer or receipt is recorded."};
    }

    internal static async Task CreateShipment(NpgsqlConnection db,NpgsqlTransaction tx,Guid orderId,
        Guid buyer,TroveShippingCalculator.Terms shipping,(DateOnly From,DateOnly To) estimate,CancellationToken ct)
    {
        var id=Guid.NewGuid();
        await using var cmd=new NpgsqlCommand("""
            INSERT INTO app.shipment(id,reuse_transaction_id,tracking_reference,method,
              original_estimate_from,original_estimate_to)
            VALUES(@id,@order,@reference,@method,@from,@to);
            INSERT INTO app.shipment_event(shipment_id,event_type,actor_user_id,note)
            VALUES(@id,'placed',@buyer,'RELAY order placed');
            """,db,tx);
        cmd.Parameters.AddWithValue("id",id);cmd.Parameters.AddWithValue("order",orderId);
        cmd.Parameters.AddWithValue("reference",$"CFX-RLY-{id:N}".ToUpperInvariant());
        cmd.Parameters.AddWithValue("method",shipping.Method);cmd.Parameters.AddWithValue("from",estimate.From);
        cmd.Parameters.AddWithValue("to",estimate.To);cmd.Parameters.AddWithValue("buyer",buyer);
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
