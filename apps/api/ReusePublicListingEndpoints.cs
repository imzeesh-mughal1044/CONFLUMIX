using System.Net.Http.Headers;
using System.Text.Json;
using Npgsql;

namespace Conflumix.Api;

public static class ReusePublicListingEndpoints
{
    public static void MapReusePublicListingEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/reuse/listings/{id:guid}", Get);
        app.MapGet("/api/reuse/listings/{id:guid}/images/{mediaId:guid}", Image);
        app.MapGet("/api/reuse/personal-sellers/{userId:guid}", PersonalSeller);
    }

    private static async Task<IResult> Get(Guid id, ConflumixDatabase db,
        SafepaySandboxClient safepay, CancellationToken ct)
    {
        if (db.DataSource is null) return Results.Problem(statusCode: 503);
        await using var connection = await db.DataSource.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            select l.id,l.title,l.description,l.asking_price,l.condition,l.classification,l.status,l.availability,
                   l.brand,l.model,l.purchase_date,l.usage_duration,l.reason_for_selling,l.warranty_status,
                   l.accessories,l.defects,l.attributes::text,l.seller_notes,l.quantity,l.negotiable,l.handover_methods,
                   locality.name,category.name,custom.name,store.name,seller.seller_type,l.created_at,l.updated_at,l.payment_methods,participation.verification_status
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
            where l.id=@id and l.status in ('active','reserved','sold') and
              (personal.id is not null or (seller.id is not null and participation.id is not null and store.id is not null))
            """, connection);
        cmd.Parameters.AddWithValue("id", id);
        Guid listingId; string title, description, condition, classification, availability, sellerName, sellerType, sellerVerification, categoryName, localityName;
        decimal price; string? brand, model, purchaseDate, usage, reason, warranty, notes; string[] accessories, defects, handover, paymentMethods; bool negotiable; int quantity; DateTime created, updated;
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
            sellerVerification=row.GetString(29);
        }
        var attributes=new List<object>();
        await using(var fields=new NpgsqlCommand("""
            select coalesce(reference.label,custom.label),field_value.value
            from app.reuse_listing listing, jsonb_each_text(listing.attributes) field_value
            left join ref.category_attribute_definition reference on reference.id::text=field_value.key
            left join app.seller_custom_attribute_definition custom on custom.id::text=field_value.key
            where listing.id=@id and coalesce(reference.label,custom.label) is not null
            order by coalesce(reference.label,custom.label)
            """,connection))
        {
            fields.Parameters.AddWithValue("id",id);await using var row=await fields.ExecuteReaderAsync(ct);
            while(await row.ReadAsync(ct))attributes.Add(new{label=row.GetString(0),value=row.GetString(1)});
        }
        var media=new List<object>();
        await using (var images=new NpgsqlCommand("select m.id,m.sort_order from app.reuse_media m join app.uploaded_asset a on a.id=m.asset_id and a.deleted_at is null and a.bucket='product-media' where m.listing_id=@id order by m.sort_order,m.id",connection))
        {
            images.Parameters.AddWithValue("id",id); await using var row=await images.ExecuteReaderAsync(ct);
            while(await row.ReadAsync(ct))media.Add(new{id=row.GetGuid(0),url=$"/api/reuse/listings/{id}/images/{row.GetGuid(0)}",sortOrder=row.GetInt32(1)});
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
        return Results.Ok(new{id=listingId,title,description,askingPrice=price,condition,classification,status="active",availability,brand,model,purchaseDate,usageDuration=usage,reasonForSelling=reason,warrantyStatus=warranty,accessories,defects,attributes,sellerNotes=notes,quantity,negotiable,handoverMethods=handover,paymentMethods,locality=localityName,category=categoryName,sellerName,sellerType,sellerVerification,createdAt=created,updatedAt=updated,media,repairs,priceHistory});
    }

    private static async Task<IResult> Image(Guid id, Guid mediaId, ConflumixDatabase db, IConfiguration config, IHttpClientFactory clients, HttpContext context, CancellationToken ct)
    {
        if (db.DataSource is null) return Results.Problem(statusCode:503);
        await using var connection=await db.DataSource.OpenConnectionAsync(ct);
        await using var cmd=new NpgsqlCommand("""
            select a.object_path,a.mime_type from app.reuse_media m
            join app.uploaded_asset a on a.id=m.asset_id and a.deleted_at is null and a.bucket='product-media'
            join app.reuse_listing l on l.id=m.listing_id and l.status in ('active','reserved','sold')
            left join app.seller_participation p on p.seller_profile_id=l.seller_profile_id and p.mode='reuse' and p.status='active'
            left join app.store s on s.seller_profile_id=l.seller_profile_id and s.mode='reuse' and s.status='active'
            left join app.app_user personal on personal.id=l.owner_user_id and personal.status='active'
            where l.id=@id and m.id=@media and (personal.id is not null or (p.id is not null and s.id is not null))
            """,connection);
        cmd.Parameters.AddWithValue("id",id);cmd.Parameters.AddWithValue("media",mediaId);
        await using var row=await cmd.ExecuteReaderAsync(ct);if(!await row.ReadAsync(ct))return Results.NotFound();
        var path=row.GetString(0);var mime=row.GetString(1);
        if(!SellerDocumentVerifier.ValidObjectPath(path)||mime is not("image/jpeg" or "image/png" or "image/webp"))return Results.NotFound();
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
