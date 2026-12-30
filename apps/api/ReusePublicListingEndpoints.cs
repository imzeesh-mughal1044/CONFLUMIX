using System.Net.Http.Headers;
using System.Text.Json;
using System.Security.Claims;
using Npgsql;

namespace Conflumix.Api;

public static class ReusePublicListingEndpoints
{
    public static void MapReusePublicListingEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/reuse/listings/{id:guid}", Get);
        app.MapGet("/api/reuse/listings/{id:guid}/images/{mediaId:guid}", Image);
        app.MapGet("/api/reuse/personal-sellers/{userId:guid}", PersonalSeller);
        app.MapGet("/api/reuse/personal-sellers/{userId:guid}/photo", PersonalSellerPhoto).RequireRateLimiting("seller");
        app.MapPost("/api/reuse/listings/{id:guid}/report", Report).RequireAuthorization().RequireRateLimiting("seller");
    }

    private sealed record ListingReport(string Reason, string? Details);

    private static async Task<IResult> Report(Guid id, ListingReport request, ClaimsPrincipal principal,
        ProfileStore profiles, ConflumixDatabase db, CancellationToken ct)
    {
        if (db.DataSource is null) return Results.StatusCode(503);
        var account = await profiles.EnsureAsync(principal, ct);
        if (account is not { Status: "active" }) return Results.Unauthorized();
        if (request.Reason is not ("fraud" or "misleading" or "inappropriate" or "other") || request.Details?.Length > 400)
            return Results.BadRequest(new { error = "Choose a valid report reason and keep details below 400 characters." });
        await using var connection = await db.DataSource.OpenObservedConnectionAsync(ct);
        await using var command = new NpgsqlCommand("""
            insert into app.moderation_record(target_type,target_id,reporter_user_id,reason,status)
            select 'reuse_listing',l.id,@reporter,@reason,'open'
            from app.reuse_listing l where l.id=@id and l.owner_user_id is not null
              and l.owner_user_id<>@reporter and l.status='active'
              and not exists(select 1 from app.moderation_record r where r.target_type='reuse_listing'
                and r.target_id=l.id and r.reporter_user_id=@reporter and r.status in ('open','under_review'))
            returning id
            """, connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("reporter", account.AccountId);
        command.Parameters.AddWithValue("reason", request.Details is { Length: > 0 }
            ? $"{request.Reason}: {request.Details.Trim()}" : request.Reason);
        return await command.ExecuteScalarAsync(ct) is Guid
            ? Results.Accepted() : Results.Conflict(new { error = "This listing cannot be reported or you already have an open report." });
    }

    private static async Task<IResult> Get(Guid id, ConflumixDatabase db,
        SafepaySandboxClient safepay, CancellationToken ct)
    {
        if (db.DataSource is null) return Results.Problem(statusCode: 503);
        await using var connection = await db.DataSource.OpenObservedConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            select l.id,l.title,l.description,l.asking_price,l.condition,l.classification,l.status,l.availability,
                   l.brand,l.model,l.purchase_date,l.usage_duration,l.reason_for_selling,l.warranty_status,
                   l.accessories,l.defects,l.attributes::text,l.seller_notes,l.quantity,l.negotiable,l.handover_methods,
                   locality.name,category.name,custom.name,
                   coalesce(store.name,case when settings.public_profile_enabled then profile.display_name end,'Individual Seller'),
                   case when personal.id is not null then 'individual' else seller.seller_type end,
                   l.created_at,l.updated_at,l.payment_methods,coalesce(participation.verification_status,'unverified'),
                   case when personal.id is not null then 'personal' else 'professional' end,
                   case when settings.public_profile_enabled then personal.id end,
                   policy.store_id is not null,l.community_region,l.community_city,l.community_area,
                   settings.public_profile_enabled and exists(select 1 from app.uploaded_asset avatar
                     where avatar.id=profile.avatar_asset_id and avatar.owner_user_id=personal.id
                       and avatar.bucket='forge-profile-media' and avatar.purpose='profile_avatar'
                       and avatar.deleted_at is null)
            from app.reuse_listing l
            left join app.seller_profile seller on seller.id=l.seller_profile_id
            left join app.seller_participation participation on participation.seller_profile_id=seller.id and participation.mode='reuse' and participation.status='active'
            left join app.store store on store.seller_profile_id=seller.id and store.mode='reuse' and store.status='active'
            left join app.store_shipping_policy policy on policy.store_id=store.id
            left join app.app_user personal on personal.id=l.owner_user_id and personal.status='active'
            left join app.user_profile profile on profile.user_id=personal.id
            left join app.user_setting settings on settings.user_id=personal.id
            left join ref.locality locality on locality.id=l.locality_id
            left join ref.category category on category.id=l.category_id
            left join app.seller_custom_category custom on custom.id=l.custom_category_id
            where l.id=@id AND l.published_at IS NOT NULL and l.status in ('active','reserved','sold') and
              (personal.id is not null or (seller.id is not null and participation.id is not null and store.id is not null AND EXISTS(SELECT 1 FROM app.app_user public_seller WHERE public_seller.id=seller.user_id AND public_seller.status='active')))
            """, connection);
        cmd.Parameters.AddWithValue("id", id);
        Guid listingId; Guid? sellerUserId; string title, description, condition, classification, status, availability, sellerName, sellerType, sellerVerification, sellerPathway, categoryName, localityName;
        decimal price; string? brand, model, purchaseDate, usage, reason, warranty, notes, communityRegion, communityCity, communityArea; string[] accessories, defects, handover, paymentMethods; bool negotiable, shippingConfigured, hasPublicPhoto; int quantity; DateTime created, updated;
        await using (var row = await cmd.ExecuteReaderAsync(ct))
        {
            if (!await row.ReadAsync(ct)) return Results.NotFound();
            listingId=row.GetGuid(0); title=row.GetString(1); description=row.GetString(2); price=row.GetDecimal(3);
            condition=row.GetString(4); classification=row.GetString(5); status=row.GetString(6); availability=row.GetString(7);
            brand=row.IsDBNull(8)?null:row.GetString(8); model=row.IsDBNull(9)?null:row.GetString(9);
            purchaseDate=row.IsDBNull(10)?null:row.GetDateTime(10).ToString("yyyy-MM-dd");
            usage=row.IsDBNull(11)?null:row.GetString(11); reason=row.IsDBNull(12)?null:row.GetString(12);
            warranty=row.IsDBNull(13)?null:row.GetString(13); accessories=row.GetFieldValue<string[]>(14); defects=row.GetFieldValue<string[]>(15);
            notes=row.IsDBNull(17)?null:row.GetString(17);
            quantity=row.GetInt32(18); negotiable=row.GetBoolean(19); handover=row.GetFieldValue<string[]>(20);
            localityName=row.IsDBNull(21)?"":row.GetString(21); categoryName=row.IsDBNull(22)?row.IsDBNull(23)?"":row.GetString(23):row.GetString(22);
            sellerName=row.GetString(24); sellerType=row.GetString(25); created=row.GetDateTime(26); updated=row.GetDateTime(27);
            paymentMethods=row.GetFieldValue<string[]>(28);
            sellerVerification=row.GetString(29); sellerPathway=row.GetString(30); sellerUserId=row.IsDBNull(31)?null:row.GetGuid(31);
            shippingConfigured=row.GetBoolean(32);
            communityRegion=row.IsDBNull(33)?null:row.GetString(33); communityCity=row.IsDBNull(34)?null:row.GetString(34);
            communityArea=row.IsDBNull(35)?null:row.GetString(35);
            hasPublicPhoto=!row.IsDBNull(36)&&row.GetBoolean(36);
        }
        var attributes=new List<object>();
        await using(var fields=new NpgsqlCommand("""
            select coalesce(reference.label,custom.label),field_value.value::text
            from app.reuse_listing listing, jsonb_each(listing.attributes) field_value
            left join ref.category_attribute_definition reference on reference.id::text=field_value.key
            left join app.seller_custom_attribute_definition custom on custom.id::text=field_value.key
            where listing.id=@id and coalesce(reference.label,custom.label) is not null
            order by coalesce(reference.label,custom.label)
            """,connection))
        {
            fields.Parameters.AddWithValue("id",id);await using var row=await fields.ExecuteReaderAsync(ct);
            while(await row.ReadAsync(ct))attributes.Add(new{label=row.GetString(0),value=JsonAttributeValues.Caption(JsonSerializer.Deserialize<JsonElement>(row.GetString(1)))});
        }
        var media=new List<object>();
        await using (var images=new NpgsqlCommand("select m.id,m.sort_order,a.mime_type from app.reuse_media m join app.uploaded_asset a on a.id=m.asset_id and a.deleted_at is null and a.bucket='product-media' where m.listing_id=@id order by m.sort_order,m.id",connection))
        {
            images.Parameters.AddWithValue("id",id); await using var row=await images.ExecuteReaderAsync(ct);
            while(await row.ReadAsync(ct))media.Add(new{id=row.GetGuid(0),url=$"/api/reuse/listings/{id}/images/{row.GetGuid(0)}",sortOrder=row.GetInt32(1),mimeType=row.GetString(2)});
        }
        var repairs=new List<object>();
        await using (var repair=new NpgsqlCommand("select event_date,component,classification,notes,parts_warranty from app.reuse_repair_disclosure where listing_id=@id order by event_date,id",connection))
        {
            repair.Parameters.AddWithValue("id",id);await using var row=await repair.ExecuteReaderAsync(ct);
            while(await row.ReadAsync(ct))repairs.Add(new{date=row.GetDateTime(0).ToString("yyyy-MM-dd"),component=row.GetString(1),type=row.GetString(2),notes=row.IsDBNull(3)?null:row.GetString(3),partsWarranty=row.IsDBNull(4)?null:row.GetString(4)});
        }
        var priceHistory=new List<object>();
        await using(var history=new NpgsqlCommand("select id,asking_price,changed_at from app.reuse_price_history where listing_id=@id order by changed_at,id",connection))
        {
            history.Parameters.AddWithValue("id",id);await using var row=await history.ExecuteReaderAsync(ct);
            while(await row.ReadAsync(ct))priceHistory.Add(new{id=row.GetGuid(0),askingPrice=row.GetDecimal(1),changedAt=row.GetDateTime(2)});
        }
        var commercialReady=sellerPathway=="professional"&&shippingConfigured&&handover.Contains("delivery")&&
            (paymentMethods.Contains("cod")||paymentMethods.Contains("safepay")&&safepay.IsConfigured);
        object? contact = null;
        if (sellerPathway == "personal" && status == "active")
        {
            await using var methods = new NpgsqlCommand("select phone,whatsapp,email from app.reuse_community_contact where listing_id=@id and consent_at is not null", connection);
            methods.Parameters.AddWithValue("id", id);
            await using var row = await methods.ExecuteReaderAsync(ct);
            if (await row.ReadAsync(ct)) contact = new {
                phone = row.IsDBNull(0) ? null : row.GetString(0),
                whatsapp = row.IsDBNull(1) ? null : row.GetString(1),
                email = row.IsDBNull(2) ? null : row.GetString(2)
            };
        }
        return Results.Ok(new{id=listingId,title,description,askingPrice=price,condition,classification,status,availability,brand,model,purchaseDate,usageDuration=usage,reasonForSelling=reason,warrantyStatus=warranty,accessories,defects,attributes,sellerNotes=sellerPathway=="personal"?null:notes,quantity,negotiable,handoverMethods=sellerPathway=="personal"?Array.Empty<string>():handover,paymentMethods=sellerPathway=="personal"?Array.Empty<string>():paymentMethods,commercialReady,contact,communityRegion,communityCity,communityArea,locality=communityArea??communityCity??localityName,category=categoryName,sellerName,sellerType,sellerPathway,sellerUserId,sellerPhotoUrl=hasPublicPhoto&&sellerUserId.HasValue?$"/api/reuse/personal-sellers/{sellerUserId}/photo":null,sellerVerification,createdAt=created,updatedAt=updated,media,repairs,priceHistory});
    }

    private static async Task<IResult> PersonalSellerPhoto(Guid userId, ConflumixDatabase db,
        IConfiguration configuration, IHttpClientFactory clients, HttpContext context, CancellationToken ct)
    {
        if (db.DataSource is null) return Results.StatusCode(503);
        string path,mime;
        await using (var connection = await db.DataSource.OpenObservedConnectionAsync(ct)) {
        await using var command = new NpgsqlCommand("""
            select asset.object_path,asset.mime_type from app.app_user owner
            join app.user_setting setting on setting.user_id=owner.id and setting.public_profile_enabled
            join app.user_profile profile on profile.user_id=owner.id
            join app.uploaded_asset asset on asset.id=profile.avatar_asset_id and asset.owner_user_id=owner.id
              and asset.purpose='profile_avatar' and asset.bucket='forge-profile-media' and asset.deleted_at is null
            where owner.id=@id and owner.status='active'
              and exists(select 1 from app.reuse_listing listing where listing.owner_user_id=owner.id and listing.status='active')
            """, connection);
        command.Parameters.AddWithValue("id", userId);
        await using var row = await command.ExecuteReaderAsync(ct);
        if (!await row.ReadAsync(ct)) return Results.NotFound();
        path = row.GetString(0); mime = row.GetString(1);
        }
        if (mime is not ("image/jpeg" or "image/png" or "image/webp")) return Results.NotFound();
        using var request = ForgePrivateStorage.CreateRequest(configuration, HttpMethod.Get, path,
            bucket: "forge-profile-media");
        if (request is null) return Results.StatusCode(503);
        try
        {
            using var response = await clients.CreateClient().SendAsync(request, ct);
            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentLength is > 5242880)
                return Results.NotFound();
            var bytes = await response.Content.ReadAsByteArrayAsync(ct);
            if (bytes.Length is < 1 or > 5242880) return Results.NotFound();
            context.Response.Headers.XContentTypeOptions = "nosniff";
            context.Response.Headers.CacheControl = "public, max-age=60";
            return Results.File(bytes, mime);
        }
        catch (HttpRequestException) { return Results.StatusCode(503); }
    }

    private static async Task<IResult> PersonalSeller(Guid userId, ConflumixDatabase db, CancellationToken ct)
    {
        if (db.DataSource is null) return Results.Problem(statusCode: 503);
        await using var connection = await db.DataSource.OpenObservedConnectionAsync(ct);
        await using (var profile = new NpgsqlCommand("""
            select coalesce(nullif(p.display_name,''),'Individual Seller'),p.bio,p.city,loc.name
            from app.app_user u join app.user_setting settings on settings.user_id=u.id and settings.public_profile_enabled
            left join app.user_profile p on p.user_id=u.id
            left join ref.locality loc on loc.id=p.locality_id
            where u.id=@user and u.status='active'
            """, connection))
        {
            profile.Parameters.AddWithValue("user", userId);
            await using var row = await profile.ExecuteReaderAsync(ct);
            if (!await row.ReadAsync(ct)) return Results.NotFound();
            var name = row.GetString(0);
            var bio = row.IsDBNull(1) ? null : row.GetString(1);
            var city = row.IsDBNull(2) ? null : row.GetString(2);
            var locality = row.IsDBNull(3) ? null : row.GetString(3);
            await row.DisposeAsync();
            await using var listings = new NpgsqlCommand("""
                select l.id,l.title,l.asking_price,coalesce(c.name,'RELAY item'),m.id
                from app.reuse_listing l
                left join ref.category c on c.id=l.category_id and c.mode='reuse' and c.is_active
                left join lateral(select m.id from app.reuse_media m join app.uploaded_asset a on a.id=m.asset_id
                  and a.deleted_at is null and a.mime_type like 'image/%' where m.listing_id=l.id order by m.is_primary desc,m.sort_order,m.id limit 1)m on true
                where l.owner_user_id=@user and l.status='active'
                order by l.published_at desc,l.id desc limit 24
                """, connection);
            listings.Parameters.AddWithValue("user", userId);
            var items = new List<object>();
            await using var rows = await listings.ExecuteReaderAsync(ct);
            while (await rows.ReadAsync(ct)) items.Add(new { id = rows.GetGuid(0), title = rows.GetString(1), askingPrice = rows.GetDecimal(2),
                category = rows.GetString(3), imageUrl = rows.IsDBNull(4) ? null : $"/api/reuse/listings/{rows.GetGuid(0)}/images/{rows.GetGuid(4)}" });
            return Results.Ok(new { userId, displayName = name, bio, city, locality, listings = items });
        }
    }

    private static async Task<IResult> Image(Guid id, Guid mediaId, ConflumixDatabase db, IConfiguration config, IHttpClientFactory clients, HttpContext context, CancellationToken ct)
    {
        if (db.DataSource is null) return Results.Problem(statusCode:503);
        string path,mime;bool community;
        await using (var connection=await db.DataSource.OpenObservedConnectionAsync(ct)) {
        await using var cmd=new NpgsqlCommand("""
            select a.object_path,a.mime_type,l.owner_user_id is not null from app.reuse_media m
            join app.uploaded_asset a on a.id=m.asset_id and a.deleted_at is null and a.bucket='product-media'
            join app.reuse_listing l on l.id=m.listing_id and l.status in ('active','reserved','sold')
            left join app.seller_participation p on p.seller_profile_id=l.seller_profile_id and p.mode='reuse' and p.status='active'
            left join app.store s on s.seller_profile_id=l.seller_profile_id and s.mode='reuse' and s.status='active'
            left join app.app_user personal on personal.id=l.owner_user_id and personal.status='active'
            where l.id=@id and m.id=@media and (personal.id is not null or (p.id is not null and s.id is not null))
            """,connection);
        cmd.Parameters.AddWithValue("id",id);cmd.Parameters.AddWithValue("media",mediaId);
        await using var row=await cmd.ExecuteReaderAsync(ct);if(!await row.ReadAsync(ct))return Results.NotFound();
        path=row.GetString(0);mime=row.GetString(1);community=row.GetBoolean(2);
        }
        if(!SellerDocumentVerifier.ValidProductMediaPath(path)||
            (mime is not("image/jpeg" or "image/png" or "image/webp") && !(community && mime=="video/mp4")))return Results.NotFound();
        var key=config.GetSection(SupabaseOptions.SectionName).Get<SupabaseOptions>()?.SecretKey;
        var url=config["Supabase:Url"];
        if(string.IsNullOrWhiteSpace(key)||!Uri.TryCreate(url,UriKind.Absolute,out var project)||project.Scheme!=Uri.UriSchemeHttps)return Results.Problem(statusCode:503);
        using var request=new HttpRequestMessage(HttpMethod.Get,$"{url!.TrimEnd('/')}/storage/v1/object/product-media/{path}");
        request.Headers.Add("apikey",key);request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",key);
        using var response=await clients.CreateClient().SendAsync(request,HttpCompletionOption.ResponseHeadersRead,ct);
        if(!response.IsSuccessStatusCode)return Results.NotFound();
        var bytes=await response.Content.ReadAsByteArrayAsync(ct);
        if(bytes.Length is <1 or >5242880)return Results.NotFound();
        context.Response.Headers.XContentTypeOptions="nosniff";context.Response.Headers.CacheControl="public, max-age=60";
        return Results.File(bytes,mime);
    }
}
