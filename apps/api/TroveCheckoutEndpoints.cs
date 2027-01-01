using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Npgsql;

namespace Conflumix.Api;

public static class TroveCheckoutEndpoints
{
    private sealed record PlaceOrder(Guid CheckoutKey, decimal ExpectedTotal, string PaymentMethod,int ShippingVersion,
        string RecipientName,string ContactEmail,string ContactPhone,string AddressLine1,
        string Area,string City,string Province,string Country,string? PostalCode,
        string? Landmark,string? DeliveryInstructions,Guid? HavenSponsorshipId=null);
    private sealed record Line(Guid CartItemId, Guid ListingId, Guid? VariantId, Guid StoreId,
        Guid SellerProfileId, string StoreName, string Title, string? Sku, string Category,
        Guid? ImageAssetId, int Quantity, int Stock, decimal BasePrice, decimal Price,
        string? Promotion, string? ReturnTerms);

    public static IEndpointRouteBuilder MapTroveCheckoutEndpoints(this IEndpointRouteBuilder app)
    {
        var group=app.MapGroup("/api/trove/checkout").RequireAuthorization().RequireRateLimiting("seller");
        group.MapGet("/quote", Quote);
        group.MapPost("/orders", Create);
        return app;
    }

    private static async Task<IResult> Quote(HttpRequest request,ClaimsPrincipal principal, ProfileStore profiles,
        ConflumixDatabase db, SafepaySandboxClient safepay, CancellationToken ct)
    {
        var buyer=await ResolveBuyer(principal,profiles,db,ct);
        if (buyer.Error is not null) return buyer.Error;
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        var lines=await LoadLines(connection,null,buyer.Id!.Value,false,ct);
        var cartCount=await CountCartItems(connection,null,buyer.Id.Value,ct);
        var city=string.IsNullOrWhiteSpace(request.Query["city"])?null:request.Query["city"].ToString().Trim();
        if(city?.Length>100)return Results.BadRequest(new{error="Invalid city."});
        var shipping=lines.Count>0 && lines.Select(x=>x.StoreId).Distinct().Count()==1
            ? await TroveShippingCalculator.ForStore(connection,null,lines[0].StoreId,city,ct):null;
        return cartCount==lines.Count ? Describe(lines,safepay.IsConfigured,shipping,city)
            : Results.Conflict(new { error="A product in your cart is unavailable. Review your cart." });
    }

    private static async Task<IResult> Create(PlaceOrder request, ClaimsPrincipal principal,
        ProfileStore profiles, ConflumixDatabase db, SafepaySandboxClient safepay, CancellationToken ct)
    {
        var sponsored=request.HavenSponsorshipId is Guid sid?await HavenContributionEndpoints.PrepareSponsorship(sid,principal,profiles,db,ct):null;
        if(request.HavenSponsorshipId.HasValue){
            if(sponsored is null||sponsored.Mode!="trove"||request.PaymentMethod!="safepay_sandbox")return Results.Conflict(new{error="Approved recipient sponsorship consent is required."});
            request=request with{RecipientName=sponsored.Value("recipientName"),ContactEmail=sponsored.Value("email"),ContactPhone=sponsored.Value("phone"),AddressLine1=sponsored.Value("line1"),Area=sponsored.Value("area"),City=sponsored.Value("city"),Province=sponsored.Value("province"),Country=sponsored.Value("country"),PostalCode=sponsored.Value("postalCode"),Landmark=sponsored.Value("landmark"),DeliveryInstructions=sponsored.Value("instructions")};
        }
        if (request.CheckoutKey==Guid.Empty || request.ExpectedTotal<=0 ||
            request.ExpectedTotal>long.MaxValue/100m ||
            request.ExpectedTotal*100m!=decimal.Truncate(request.ExpectedTotal*100m) ||
            request.PaymentMethod is not ("cod" or "safepay_sandbox") ||request.ShippingVersion<1||
            !ValidDelivery(request))
            return Results.BadRequest(new { error="Provide valid recipient, email, phone and complete Pakistan delivery details." });
        if (request.PaymentMethod=="safepay_sandbox" && !safepay.IsConfigured)
            return Results.StatusCode(503);
        var buyer=await ResolveBuyer(principal,profiles,db,ct);
        if (buyer.Error is not null) return buyer.Error;
        var buyerId=buyer.Id!.Value;
        var digest=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            System.Text.Json.JsonSerializer.Serialize(new {
                ExpectedAmountMinor=decimal.ToInt64(request.ExpectedTotal*100m),request.PaymentMethod,request.ShippingVersion,
                request.RecipientName,request.ContactEmail,request.ContactPhone,
                request.AddressLine1,request.Area,request.City,request.Province,
                request.Country,request.PostalCode,request.Landmark,request.DeliveryInstructions,request.HavenSponsorshipId
            })))).ToLowerInvariant();
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx=await connection.BeginTransactionAsync(System.Data.IsolationLevel.Serializable,ct);
        try
        {
            await using (var prior=new NpgsqlCommand("""
                SELECT id,total,payment_method,checkout_digest FROM app.sales_order
                WHERE buyer_user_id=@buyer AND checkout_key=@key
                """,connection,tx))
            {
                prior.Parameters.AddWithValue("buyer",buyerId);
                prior.Parameters.AddWithValue("key",request.CheckoutKey);
                await using var reader=await prior.ExecuteReaderAsync(ct);
                if (await reader.ReadAsync(ct))
                {
                    if (reader.GetString(3)!=digest)
                        return Results.Conflict(new { error="This checkout key was already used with different order details." });
                    return Results.Ok(new { orderId=reader.GetGuid(0),total=reader.GetDecimal(1),
                        paymentMethod=reader.GetString(2),alreadyCreated=true });
                }
            }
            var lines=await LoadLines(connection,tx,buyerId,true,ct,sponsored);
            var cartCount=sponsored is null?await CountCartItems(connection,tx,buyerId,ct):1;
            if(sponsored is not null&&!await HavenContributionEndpoints.ValidateSponsorship(connection,tx,sponsored,buyerId,ct))return Results.Conflict(new{error="Sponsorship requirements or availability changed. Review the current quote."});
            if (cartCount!=lines.Count)
                return Results.Conflict(new { error="A product in your cart is unavailable. Review your cart." });
            if (lines.Count==0) return Results.Conflict(new { error="Your cart is empty." });
            if (lines.Any(x=>x.Quantity<1 || x.Quantity>x.Stock || x.Price<=0))
                return Results.Conflict(new { error="A product is unavailable or stock changed. Review your cart." });
            if (lines.Select(x=>x.StoreId).Distinct().Count()!=1)
                return Results.Conflict(new { error="Checkout one TROVE store at a time. Remove items from other stores and try again." });
            var shipping=await TroveShippingCalculator.ForStore(connection,tx,lines[0].StoreId,request.City,ct);
            if(shipping is null)return Results.Conflict(new{error="The seller has not configured delivery yet."});
            if(shipping.Version!=request.ShippingVersion)return Results.Conflict(new{error="Delivery settings changed. Review and confirm the new quote."});
            if(!shipping.DestinationSupported)return Results.Conflict(new{error=shipping.Warning});
            var productTotal=lines.Sum(x=>x.Price*x.Quantity);
            var total=productTotal+shipping.Charge;
            if (total>decimal.MaxValue/100 || total*100!=decimal.Truncate(total*100))
                return Results.Conflict(new { error="The amount cannot be represented in PKR minor units." });
            if (total!=request.ExpectedTotal)
                return Results.Conflict(new { error="The order amount changed. Review and confirm the current quote.",total,currency="PKR" });
            var orderId=Guid.NewGuid();
            var first=lines[0];
            await using var sellerOwner=new NpgsqlCommand("SELECT user_id FROM app.seller_profile WHERE id=@seller",connection,tx);
            sellerOwner.Parameters.AddWithValue("seller",first.SellerProfileId);
            var sellerUserId=(Guid)(await sellerOwner.ExecuteScalarAsync(ct))!;
            var subtotal=lines.Sum(x=>x.BasePrice*x.Quantity);
            var address=new {line1=request.AddressLine1.Trim(),area=request.Area.Trim(),city=request.City.Trim(),
                province=request.Province.Trim(),country="Pakistan",postalCode=request.PostalCode?.Trim(),
                landmark=request.Landmark?.Trim(),instructions=request.DeliveryInstructions?.Trim()};
            var addressText=$"{address.line1}, {address.area}, {address.city}, {address.province}, Pakistan";
            var estimate=request.PaymentMethod=="cod"?TroveShippingCalculator.Estimate(DateTime.UtcNow,shipping):
                ((DateOnly From,DateOnly To)?)null;
            var reference=$"TRV-{DateTime.UtcNow:yyyyMMdd}-{orderId.ToString("N")[..10].ToUpperInvariant()}";
            await using (var order=new NpgsqlCommand("""
                INSERT INTO app.sales_order
                  (id,reference,buyer_user_id,seller_profile_id,store_id,status,currency,
                   subtotal,discount_total,total,payment_state,payment_method,checkout_key,
                   checkout_digest,buyer_contact_snapshot,delivery_address_snapshot,
                   store_name_snapshot,return_policy_snapshot,reservation_expires_at,
                   recipient_name_snapshot,contact_email_snapshot,contact_phone_snapshot,address_snapshot,
                   delivery_method_snapshot,delivery_charge,processing_min_days_snapshot,
                   processing_max_days_snapshot,transit_min_days_snapshot,transit_max_days_snapshot,
                   original_delivery_from,original_delivery_to)
                VALUES (@id,@reference,@buyer,@seller,@store,'pending','PKR',
                    @subtotal,@discount,@total,@payment_state,@payment_method,@key,
                    @digest,@contact,@address,@store_name,@return_terms,@expires,
                    @recipient,@email,@phone,@address_json,@delivery_method,@delivery_charge,
                    @pmin,@pmax,@tmin,@tmax,@estimate_from,@estimate_to)
                """,connection,tx))
            {
                order.Parameters.AddWithValue("id",orderId);
                order.Parameters.AddWithValue("reference",reference);
                order.Parameters.AddWithValue("buyer",buyerId);
                order.Parameters.AddWithValue("seller",first.SellerProfileId);
                order.Parameters.AddWithValue("store",first.StoreId);
                order.Parameters.AddWithValue("subtotal",subtotal);
                order.Parameters.AddWithValue("discount",subtotal-productTotal);
                order.Parameters.AddWithValue("total",total);
                order.Parameters.AddWithValue("payment_state",request.PaymentMethod=="cod"?"not_collected":"pending_sandbox");
                order.Parameters.AddWithValue("payment_method",request.PaymentMethod);
                order.Parameters.AddWithValue("key",request.CheckoutKey);
                order.Parameters.AddWithValue("digest",digest);
                order.Parameters.AddWithValue("contact",request.ContactPhone.Trim());
                order.Parameters.AddWithValue("address",addressText);
                order.Parameters.AddWithValue("recipient",request.RecipientName.Trim());
                order.Parameters.AddWithValue("email",request.ContactEmail.Trim());
                order.Parameters.AddWithValue("phone",request.ContactPhone.Trim());
                order.Parameters.Add("address_json",NpgsqlTypes.NpgsqlDbType.Jsonb).Value=
                    System.Text.Json.JsonSerializer.Serialize(address);
                order.Parameters.AddWithValue("delivery_method",shipping.Method);
                order.Parameters.AddWithValue("delivery_charge",shipping.Charge);
                order.Parameters.AddWithValue("pmin",shipping.ProcessingMin);
                order.Parameters.AddWithValue("pmax",shipping.ProcessingMax);
                order.Parameters.AddWithValue("tmin",shipping.TransitMin);
                order.Parameters.AddWithValue("tmax",shipping.TransitMax);
                order.Parameters.AddWithValue("estimate_from",(object?)estimate?.From??DBNull.Value);
                order.Parameters.AddWithValue("estimate_to",(object?)estimate?.To??DBNull.Value);
                order.Parameters.AddWithValue("store_name",first.StoreName);
                order.Parameters.AddWithValue("return_terms",(object?)first.ReturnTerms??DBNull.Value);
                order.Parameters.AddWithValue("expires",request.PaymentMethod=="cod"
                    ? DBNull.Value : DateTime.UtcNow.AddHours(2));
                await order.ExecuteNonQueryAsync(ct);
            }
            foreach (var line in lines)
            {
                if (line.VariantId is Guid variantId)
                {
                    await using var variantLock=new NpgsqlCommand("""
                        SELECT price FROM app.listing_variant WHERE id=@id AND listing_id=@listing
                          AND is_active FOR UPDATE
                        """,connection,tx);
                    variantLock.Parameters.AddWithValue("id",variantId);
                    variantLock.Parameters.AddWithValue("listing",line.ListingId);
                    if (await variantLock.ExecuteScalarAsync(ct) is not decimal currentVariantPrice ||
                        currentVariantPrice!=line.BasePrice)
                        return Results.Conflict(new { error="A product option changed. Review your cart." });
                }
                var stockTable=line.VariantId is null ? "app.product_listing" : "app.listing_variant";
                await using (var stock=new NpgsqlCommand($"""
                    UPDATE {stockTable} SET stock_quantity=stock_quantity-@qty,updated_at=now()
                    WHERE id=@id AND stock_quantity>=@qty
                    """,connection,tx))
                {
                    stock.Parameters.AddWithValue("id",(object?)line.VariantId??line.ListingId);
                    stock.Parameters.AddWithValue("qty",line.Quantity);
                    if (await stock.ExecuteNonQueryAsync(ct)!=1)
                        return Results.Conflict(new { error="Stock changed. Review your cart." });
                }
                await using var item=new NpgsqlCommand("""
                    INSERT INTO app.sales_order_item
                    (order_id,listing_id,variant_id,title_snapshot,sku_snapshot,
                     category_name_snapshot,image_asset_id,quantity,unit_price,
                     original_unit_price,promotion_name,subtotal)
                    VALUES (@order,@listing,@variant,@title,@sku,@category,@image,@qty,
                            @price,@base,@promotion,@subtotal)
                    """,connection,tx);
                item.Parameters.AddWithValue("order",orderId);
                item.Parameters.AddWithValue("listing",line.ListingId);
                item.Parameters.AddWithValue("variant",(object?)line.VariantId??DBNull.Value);
                item.Parameters.AddWithValue("title",line.Title);
                item.Parameters.AddWithValue("sku",(object?)line.Sku??DBNull.Value);
                item.Parameters.AddWithValue("category",line.Category);
                item.Parameters.AddWithValue("image",(object?)line.ImageAssetId??DBNull.Value);
                item.Parameters.AddWithValue("qty",line.Quantity);
                item.Parameters.AddWithValue("price",line.Price);
                item.Parameters.AddWithValue("base",line.BasePrice);
                item.Parameters.AddWithValue("promotion",(object?)line.Promotion??DBNull.Value);
                item.Parameters.AddWithValue("subtotal",line.Price*line.Quantity);
                await item.ExecuteNonQueryAsync(ct);
                if(line.Stock==line.Quantity)
                    await NotificationEndpoints.Add(connection,tx,sellerUserId,"trove","trove_stock_out",
                        "TROVE product out of stock",$"{line.Title} has no available units after a new reservation.",
                        "product_listing",line.ListingId,$"/dashboard/new-products/products",
                        $"product:{line.ListingId}:out:order:{orderId}",ct);
                else
                {
                    await using var alert=new NpgsqlCommand("SELECT low_stock_threshold FROM app.product_listing WHERE id=@id",connection,tx);
                    alert.Parameters.AddWithValue("id",line.ListingId);
                    if(await alert.ExecuteScalarAsync(ct) is int threshold &&
                        line.Stock>threshold && line.Stock-line.Quantity<=threshold)
                        await NotificationEndpoints.Add(connection,tx,sellerUserId,"trove","trove_stock_low",
                            "TROVE stock is low",$"{line.Title} reached its configured low-stock threshold ({threshold}).",
                            "product_listing",line.ListingId,"/dashboard/new-products/products",
                            $"product:{line.ListingId}:low:order:{orderId}",ct);
                }
            }
            await using (var history=new NpgsqlCommand("""
                INSERT INTO app.sales_order_status_history
                    (order_id,from_status,to_status,actor_user_id,actor_role,note)
                VALUES (@order,NULL,'pending',@buyer,'buyer',@note)
                """,connection,tx))
            {
                history.Parameters.AddWithValue("order",orderId);
                history.Parameters.AddWithValue("buyer",buyerId);
                history.Parameters.AddWithValue("note",request.PaymentMethod=="cod"
                    ? "Order placed with Cash on Delivery" : "Order placed for Safepay Sandbox checkout");
                await history.ExecuteNonQueryAsync(ct);
            }
            var paymentId=Guid.NewGuid();
            await using (var payment=new NpgsqlCommand("""
                INSERT INTO app.payment
                  (id,mode,subject_type,subject_id,payer_user_id,method,state,amount_minor)
                VALUES (@id,'trove','trove_order',@order,@buyer,@method,@state,@amount)
                """,connection,tx))
            {
                payment.Parameters.AddWithValue("id",paymentId);
                payment.Parameters.AddWithValue("order",orderId);
                payment.Parameters.AddWithValue("buyer",buyerId);
                payment.Parameters.AddWithValue("method",request.PaymentMethod);
                payment.Parameters.AddWithValue("state",request.PaymentMethod=="cod"?"not_collected":"pending_sandbox");
                payment.Parameters.AddWithValue("amount",decimal.ToInt64(total*100));
                await payment.ExecuteNonQueryAsync(ct);
            }
            if (request.PaymentMethod=="safepay_sandbox")
            {
                await using var attempt=new NpgsqlCommand("""
                    INSERT INTO app.payment_attempt (payment_id,order_id,amount_minor,expires_at)
                    VALUES (@payment,@order,@amount,now()+interval '2 hours')
                    """,connection,tx);
                attempt.Parameters.AddWithValue("payment",paymentId);
                attempt.Parameters.AddWithValue("order",orderId);
                attempt.Parameters.AddWithValue("amount",decimal.ToInt64(total*100));
                await attempt.ExecuteNonQueryAsync(ct);
            }
            if(request.PaymentMethod=="cod"&&estimate is not null)
            {
                var shipmentId=Guid.NewGuid();
                await using var shipment=new NpgsqlCommand("""
                    INSERT INTO app.shipment(id,order_id,tracking_reference,method,
                      original_estimate_from,original_estimate_to)
                    VALUES (@id,@order,@reference,@method,@from,@to)
                    """,connection,tx);
                shipment.Parameters.AddWithValue("id",shipmentId);
                shipment.Parameters.AddWithValue("order",orderId);
                shipment.Parameters.AddWithValue("reference",$"CFX-SHP-{shipmentId:N}".ToUpperInvariant());
                shipment.Parameters.AddWithValue("method",shipping.Method);
                shipment.Parameters.AddWithValue("from",estimate.Value.From);
                shipment.Parameters.AddWithValue("to",estimate.Value.To);
                await shipment.ExecuteNonQueryAsync(ct);
                await using var eventCommand=new NpgsqlCommand("""
                    INSERT INTO app.shipment_event(shipment_id,event_type,actor_user_id,note)
                    VALUES (@shipment,'placed',@buyer,'COD order placed')
                    """,connection,tx);
                eventCommand.Parameters.AddWithValue("shipment",shipmentId);
                eventCommand.Parameters.AddWithValue("buyer",buyerId);
                await eventCommand.ExecuteNonQueryAsync(ct);
                await NotificationEndpoints.Add(connection,tx,sellerUserId,"trove","trove_order_placed",
                        "New TROVE COD order",$"Order {reference} needs your review.","trove_order",orderId,
                        $"/dashboard/new-products/orders/{orderId}",$"order:{orderId}:seller:placed",ct);
                await NotificationEndpoints.Add(connection,tx,buyerId,"trove","trove_order_placed",
                    "TROVE order placed",$"Order {reference} was placed with Cash on Delivery.",
                    "trove_order",orderId,$"/new-products/checkout/result?orderId={orderId}",
                    $"order:{orderId}:buyer:placed",ct);
            }
            // A shared cart may also hold RELAY items. Preserve those lines in the
            // active cart while recording this TROVE cart as converted.
            if(sponsored is null){
            await using (var converted=new NpgsqlCommand("""
                UPDATE app.cart SET status='converted',updated_at=now()
                WHERE buyer_user_id=@buyer AND status='active'
                """,connection,tx))
            {
                converted.Parameters.AddWithValue("buyer",buyerId);
                await converted.ExecuteNonQueryAsync(ct);
            }
            await using (var carry=new NpgsqlCommand("""
                WITH new_cart AS (
                    INSERT INTO app.cart(buyer_user_id,status)
                    SELECT @buyer,'active'
                    WHERE EXISTS (
                        SELECT 1 FROM app.cart_item ci JOIN app.cart c ON c.id=ci.cart_id
                        WHERE c.buyer_user_id=@buyer AND c.status='converted'
                          AND ci.reuse_listing_id IS NOT NULL)
                    RETURNING id)
                UPDATE app.cart_item ci SET cart_id=(SELECT id FROM new_cart)
                FROM app.cart c WHERE c.id=ci.cart_id AND c.buyer_user_id=@buyer
                  AND c.status='converted' AND ci.reuse_listing_id IS NOT NULL
                  AND EXISTS(SELECT 1 FROM new_cart)
                """,connection,tx))
            {
                carry.Parameters.AddWithValue("buyer",buyerId);
                await carry.ExecuteNonQueryAsync(ct);
            }
            }
            if(sponsored is not null)await HavenContributionEndpoints.AttachSponsorship(connection,tx,sponsored,buyerId,orderId,ct);
            await tx.CommitAsync(ct);
            if (request.PaymentMethod=="safepay_sandbox")
            {
                try
                {
                    var tracker=await safepay.StartAsync(orderId,decimal.ToInt64(total*100),ct);
                    await using var saved=new NpgsqlCommand("""
                        UPDATE app.payment_attempt SET tracker_token=@tracker,state='pending'
                        WHERE order_id=@order AND state='initializing'
                        """,connection);
                    saved.Parameters.AddWithValue("order",orderId);
                    saved.Parameters.AddWithValue("tracker",tracker);
                    if (await saved.ExecuteNonQueryAsync(ct)!=1)
                        return Results.Problem("Payment session needs reconciliation.",statusCode:503);
                    string? checkoutUrl;
                    try { checkoutUrl=await safepay.ResumeAsync(orderId,tracker,ct); }
                    catch (Exception error) when (error is HttpRequestException or TaskCanceledException or
                        InvalidOperationException or System.Text.Json.JsonException)
                    {
                        checkoutUrl=null;
                    }
                    return Results.Created($"/api/trove/orders/{orderId}",new {
                        orderId,reference,total,currency="PKR",paymentMethod="safepay_sandbox",
                        paymentState="pending_sandbox",status="pending",checkoutUrl });
                }
                catch (Exception error) when (error is HttpRequestException or TaskCanceledException or
                    InvalidOperationException or System.Text.Json.JsonException)
                {
                    await using var uncertain=new NpgsqlCommand("""
                        UPDATE app.payment_attempt SET state='reconciliation_required',failure_code='setup_uncertain'
                        WHERE order_id=@order AND state='initializing'
                        """,connection);
                    uncertain.Parameters.AddWithValue("order",orderId);
                    await uncertain.ExecuteNonQueryAsync(ct);
                    await using var orderState=new NpgsqlCommand("""
                        UPDATE app.sales_order SET payment_state='reconciliation_required',updated_at=now()
                        WHERE id=@order AND payment_state='pending_sandbox'
                        """,connection);
                    orderState.Parameters.AddWithValue("order",orderId);
                    await orderState.ExecuteNonQueryAsync(ct);
                    await using var paymentState=new NpgsqlCommand("""
                        UPDATE app.payment SET state='reconciliation_required',updated_at=now()
                        WHERE id=@payment AND state='pending_sandbox'
                        """,connection);
                    paymentState.Parameters.AddWithValue("payment",paymentId);
                    await paymentState.ExecuteNonQueryAsync(ct);
                    return Results.Problem("Safepay session could not be confirmed. The order is held for reconciliation.",statusCode:503);
                }
            }
            return Results.Created($"/api/trove/orders/{orderId}",new {
                orderId,reference,total,currency="PKR",paymentMethod="cod",
                paymentState="not_collected",status="pending" });
        }
        catch (PostgresException error) when (error.SqlState is "40001" or "23505" or "23514" or "42501" or "40P01")
        {
            await using var retry=await db.DataSource!.OpenObservedConnectionAsync(ct);
            await using var existing=new NpgsqlCommand("""
                SELECT id,total,payment_method,checkout_digest FROM app.sales_order
                WHERE buyer_user_id=@buyer AND checkout_key=@key
                """,retry);
            existing.Parameters.AddWithValue("buyer",buyerId);
            existing.Parameters.AddWithValue("key",request.CheckoutKey);
            await using var reader=await existing.ExecuteReaderAsync(ct);
            if (await reader.ReadAsync(ct))
            {
                if (reader.GetString(3)!=digest)
                    return Results.Conflict(new { error="This checkout key was already used with different order details." });
                return Results.Ok(new { orderId=reader.GetGuid(0),total=reader.GetDecimal(1),
                    paymentMethod=reader.GetString(2),alreadyCreated=true });
            }
            return Results.Conflict(new { error="Checkout changed or this request was already submitted. Refresh your orders." });
        }
    }

    private static async Task<(Guid? Id,IResult? Error)> ResolveBuyer(
        ClaimsPrincipal principal,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        if (db.DataSource is null) return (null,Results.StatusCode(503));
        var profile=await profiles.EnsureAsync(principal,ct);
        if (profile is null) return (null,Results.Unauthorized());
        return profile.Status=="active" ? (profile.AccountId,null) : (null,Results.Forbid());
    }

    private static IResult Describe(List<Line> lines,bool safepayAvailable,
        TroveShippingCalculator.Terms? shipping,string? city)
    {
        var paymentMethods=safepayAvailable ? new[] { "cod", "safepay_sandbox" } : new[] { "cod" };
        if (lines.Count==0) return Results.Ok(new { items=Array.Empty<object>(),total=0,currency="PKR",eligible=false,paymentMethods });
        var oneStore=lines.Select(x=>x.StoreId).Distinct().Count()==1;
        var valid=lines.All(x=>x.Quantity>0 && x.Quantity<=x.Stock && x.Price>0);
        var productTotal=lines.Sum(x=>x.Price*x.Quantity);
        return Results.Ok(new {
            items=lines.Select(x=>new { x.ListingId,x.VariantId,x.Title,x.Quantity,x.Stock,
                x.StoreId,x.StoreName,x.BasePrice,x.Price,x.Promotion,
                lineTotal=x.Price*x.Quantity }),
            subtotal=lines.Sum(x=>x.BasePrice*x.Quantity),
            discountTotal=lines.Sum(x=>(x.BasePrice-x.Price)*x.Quantity),
            deliveryCharge=shipping?.Charge,deliveryMethod=shipping?.Method,
            shippingVersion=shipping?.Version,
            processingMinDays=shipping?.ProcessingMin,processingMaxDays=shipping?.ProcessingMax,
            transitMinDays=shipping?.TransitMin,transitMaxDays=shipping?.TransitMax,
            total=shipping is null?productTotal:productTotal+shipping.Charge,currency="PKR",
            eligible=oneStore&&valid&&!string.IsNullOrWhiteSpace(city)&&shipping?.DestinationSupported==true,oneStore,paymentMethods,
            warning=!oneStore?"Checkout one TROVE store at a time.":!valid?
                "A product or quantity is no longer available.":shipping is null?
                "The seller has not configured delivery yet.":string.IsNullOrWhiteSpace(city)?
                "Enter your delivery city to confirm coverage.":shipping.Warning
        });
    }

    private static bool ValidDelivery(PlaceOrder input)
    {
        static bool Text(string? value,int min,int max)=>value is not null&&
            value.Trim().Length>=min&&value.Trim().Length<=max;
        if(!Text(input.RecipientName,2,120)||!Text(input.AddressLine1,4,160)||
            !Text(input.Area,2,120)||!Text(input.City,2,100)||
            !Text(input.ContactEmail,5,254)||!Text(input.ContactPhone,10,24)||
            !string.Equals(input.Country?.Trim(),"Pakistan",StringComparison.OrdinalIgnoreCase)||
            input.Province is not ("Punjab" or "Sindh" or "Khyber Pakhtunkhwa" or "Balochistan" or
                "Islamabad Capital Territory" or "Azad Jammu and Kashmir" or "Gilgit-Baltistan")||
            input.PostalCode?.Length>20||input.Landmark?.Length>160||input.DeliveryInstructions?.Length>500)
            return false;
        if(!System.Net.Mail.MailAddress.TryCreate(input.ContactEmail,out var email)||
            email.Address!=input.ContactEmail.Trim())return false;
        var digits=input.ContactPhone.Count(char.IsDigit);
        return digits is >=10 and <=15&&input.ContactPhone.All(c=>char.IsDigit(c)||c is '+' or '-' or ' ' or '(' or ')');
    }

    private static async Task<List<Line>> LoadLines(NpgsqlConnection connection,NpgsqlTransaction? tx,
        Guid buyer,bool lockStock,CancellationToken ct,HavenCheckoutContext? sponsored=null)
    {
        var lockClause=lockStock ? sponsored is null?"FOR UPDATE OF c,ci,p":"FOR UPDATE OF p" : "";
        var source=sponsored is null?"app.cart c JOIN app.cart_item ci ON ci.cart_id=c.id":"(SELECT @buyer::uuid buyer_user_id,'active'::text status) c CROSS JOIN (SELECT @selection::uuid id,@selection::uuid listing_id,@variant::uuid variant_id,@quantity::integer quantity) ci";
        await using var command=new NpgsqlCommand($"""
            SELECT ci.id,p.id,ci.variant_id,p.store_id,p.seller_profile_id,s.name,p.title,
                   COALESCE(v.sku,p.sku),COALESCE(category.name,custom.name,'Uncategorized'),
                   media.asset_id,ci.quantity,
                   CASE WHEN ci.variant_id IS NULL THEN p.stock_quantity ELSE COALESCE(v.stock_quantity,0) END,
                   COALESCE(v.price,p.price),COALESCE(offer.price,v.price,p.price),
                   offer.name,p.return_terms
            FROM {source}
            JOIN app.product_listing p ON p.id=ci.listing_id AND p.status='published'
            JOIN app.store s ON s.id=p.store_id AND s.status='active' AND s.mode='trove'
            JOIN app.seller_participation sp ON sp.seller_profile_id=p.seller_profile_id
                AND sp.mode='trove' AND sp.status='active'
            JOIN app.seller_profile seller ON seller.id=p.seller_profile_id AND seller.user_id<>@buyer
            LEFT JOIN app.listing_variant v ON v.id=ci.variant_id AND v.listing_id=p.id AND v.is_active
            LEFT JOIN ref.category category ON category.id=p.category_id
            LEFT JOIN app.seller_custom_category custom ON custom.id=p.custom_category_id
            LEFT JOIN LATERAL (
                SELECT pm.asset_id FROM app.product_media pm WHERE pm.listing_id=p.id
                AND pm.kind='image' ORDER BY pm.is_primary DESC,pm.sort_order,pm.id LIMIT 1
            ) media ON true
            LEFT JOIN LATERAL (
                WITH candidate AS (
                    SELECT DISTINCT promotion.id,promotion.name,
                        round(CASE WHEN promotion.discount_type='percentage'
                            THEN p.price*(1-promotion.discount_value/100)
                            ELSE p.price-promotion.discount_value END,0) AS price
                    FROM app.promotion promotion JOIN app.promotion_scope scope
                      ON scope.promotion_id=promotion.id AND scope.store_id=p.store_id
                    WHERE promotion.store_id=p.store_id AND promotion.enabled
                      AND (now() AT TIME ZONE 'Asia/Karachi')::date
                          BETWEEN promotion.start_date AND promotion.end_date
                      AND (scope.product_listing_id=p.id OR scope.category_id=p.category_id)
                      AND p.price>0 AND
                        (promotion.discount_type<>'fixed' OR promotion.discount_value<p.price)
                ) SELECT name,price FROM candidate WHERE (SELECT count(*) FROM candidate)=1
            ) offer ON ci.variant_id IS NULL
            WHERE c.buyer_user_id=@buyer AND c.status='active' AND ci.listing_id IS NOT NULL
              AND (ci.variant_id IS NULL OR v.id IS NOT NULL)
            ORDER BY p.id,ci.id {lockClause}
            """,connection,tx);
        command.Parameters.AddWithValue("buyer",buyer);
        if(sponsored is not null){command.Parameters.AddWithValue("selection",sponsored.ListingId);command.Parameters.Add("variant",NpgsqlTypes.NpgsqlDbType.Uuid).Value=(object?)sponsored.VariantId??DBNull.Value;command.Parameters.AddWithValue("quantity",sponsored.Quantity);}
        var lines=new List<Line>();
        await using var reader=await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            lines.Add(new Line(reader.GetGuid(0),reader.GetGuid(1),reader.IsDBNull(2)?null:reader.GetGuid(2),
                reader.GetGuid(3),reader.GetGuid(4),reader.GetString(5),reader.GetString(6),
                reader.IsDBNull(7)?null:reader.GetString(7),reader.GetString(8),
                reader.IsDBNull(9)?null:reader.GetGuid(9),reader.GetInt32(10),reader.GetInt32(11),
                reader.GetDecimal(12),reader.GetDecimal(13),reader.IsDBNull(14)?null:reader.GetString(14),
                reader.IsDBNull(15)?null:reader.GetString(15)));
        return lines;
    }

    internal static async Task<object?> SponsorQuote(NpgsqlConnection c,NpgsqlTransaction tx,HavenCheckoutContext sponsor,Guid buyer,CancellationToken ct){
        var lines=await LoadLines(c,tx,buyer,false,ct,sponsor);if(lines.Count!=1||lines[0].Quantity>lines[0].Stock)return null;var line=lines[0];var shipping=await TroveShippingCalculator.ForStore(c,tx,line.StoreId,sponsor.Value("city"),ct);if(shipping is null||!shipping.DestinationSupported)return null;
        return new{sponsorshipId=sponsor.Id,mode="trove",listingId=line.ListingId,variantId=line.VariantId,quantity=line.Quantity,title=line.Title,merchandise=line.Price*line.Quantity,deliveryCharge=shipping.Charge,total=line.Price*line.Quantity+shipping.Charge,shippingVersion=shipping.Version,city=sponsor.Value("city"),currency="PKR",beneficiary="recipient organization",terms="Existing commercial checkout; sponsor pays, organization is beneficiary. No personal ownership transfer or physical receipt is recorded."};
    }

    private static async Task<int> CountCartItems(NpgsqlConnection connection,NpgsqlTransaction? tx,
        Guid buyer,CancellationToken ct)
    {
        await using var command=new NpgsqlCommand("""
            SELECT count(*) FROM app.cart c JOIN app.cart_item ci ON ci.cart_id=c.id
            WHERE c.buyer_user_id=@buyer AND c.status='active' AND ci.listing_id IS NOT NULL
            """,connection,tx);
        command.Parameters.AddWithValue("buyer",buyer);
        return Convert.ToInt32(await command.ExecuteScalarAsync(ct));
    }
}
