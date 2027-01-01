using System.Text.Json;
using Npgsql;
using System.Net.Http.Headers;

namespace Conflumix.Api;

public static class TrovePublicProductEndpoints
{
    public static void MapTrovePublicProductEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/trove/products", (ConflumixDatabase db, CancellationToken ct) => List(db, null, ct));
        app.MapGet("/api/stores/{storeId:guid}/products", (Guid storeId, ConflumixDatabase db, CancellationToken ct) => List(db, storeId, ct));
        app.MapGet("/api/stores/{storeId:guid}/trove-rating", StoreRating);
        app.MapGet("/api/trove/products/{id:guid}", Get);
        app.MapGet("/api/trove/products/{id:guid}/images/{mediaId:guid}", Image);
    }

    private static async Task<IResult> StoreRating(Guid storeId,ConflumixDatabase db,CancellationToken ct)
    {
        if(db.DataSource is null)return Results.StatusCode(503);
        await using var connection=await db.DataSource.OpenObservedConnectionAsync(ct);
        await using var command=new NpgsqlCommand("""
            SELECT count(r.id)::bigint,round(avg(r.rating)::numeric,1)
            FROM app.store s LEFT JOIN app.product_listing p ON p.store_id=s.id
            LEFT JOIN app.review r ON r.product_listing_id=p.id AND r.mode='trove' AND r.status='published'
            WHERE s.id=@store AND s.mode='trove' AND s.status='active'
            """,connection);
        command.Parameters.AddWithValue("store",storeId);
        await using var row=await command.ExecuteReaderAsync(ct);await row.ReadAsync(ct);
        return Results.Ok(new{count=row.GetInt64(0),average=row.IsDBNull(1)?(decimal?)null:row.GetDecimal(1),
            label="Product feedback from verified purchases"});
    }

    private static async Task<IResult> List(ConflumixDatabase db, Guid? storeId, CancellationToken ct)
    {
        if (db.DataSource is null) return Results.Problem(statusCode: 503);
        await using var connection = await db.DataSource.OpenObservedConnectionAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            select p.id,p.store_id,p.section_id,p.title,p.description,coalesce(offer.price,p.price),
                   case when p.status='sold_out' then 0 else coalesce(variant_stock.quantity,p.stock_quantity) end,p.created_at,
                   s.name,coalesce(c.name,cc.name,'Uncategorized'),m.id,a.object_path,p.price,offer.name,offer.end_date,
                   rating.rating_count,rating.rating_average,
                   EXISTS(SELECT 1 FROM app.listing_variant v WHERE v.listing_id=p.id AND v.is_active),
                   (SELECT min(v.price) FROM app.listing_variant v WHERE v.listing_id=p.id AND v.is_active)
            from app.product_listing p join app.store s on s.id=p.store_id and s.status='active'
            join app.seller_participation sp on sp.seller_profile_id=p.seller_profile_id and sp.mode='trove' and sp.status='active'
            left join ref.category c on c.id=p.category_id
            left join app.seller_custom_category cc on cc.id=p.custom_category_id
            left join lateral (select sum(v.stock_quantity)::integer as quantity from app.listing_variant v
              where v.listing_id=p.id and v.is_active having count(*)>0) variant_stock on true
                   left join app.product_media m on m.listing_id=p.id and m.is_primary
                   left join app.uploaded_asset a on a.id=m.asset_id and a.deleted_at is null and a.bucket='product-media'
            left join lateral (
                with candidate as (
                    select distinct promotion.id,promotion.name,promotion.end_date,
                        round(case when promotion.discount_type='percentage'
                            then p.price*(1-promotion.discount_value/100)
                            else p.price-promotion.discount_value end,0) as price
                    from app.promotion promotion
                    join app.promotion_scope scope on scope.promotion_id=promotion.id and scope.store_id=p.store_id
                    where promotion.store_id=p.store_id and promotion.enabled
                      and (now() at time zone 'Asia/Karachi')::date between promotion.start_date and promotion.end_date
                      and (scope.product_listing_id=p.id or scope.category_id=p.category_id)
                      and p.price>0 and (promotion.discount_type<>'fixed' or promotion.discount_value<p.price)
                ) select name,end_date,price from candidate where (select count(*) from candidate)=1
            ) offer on true
            left join lateral (select count(*)::bigint rating_count,round(avg(r.rating)::numeric,1) rating_average
                from app.review r where r.mode='trove' and r.status='published'
                  and r.product_listing_id=p.id) rating on true
            where p.status in ('published','sold_out') AND p.published_at IS NOT NULL AND EXISTS(SELECT 1 FROM app.seller_profile public_seller JOIN app.app_user public_owner ON public_owner.id=public_seller.user_id AND public_owner.status='active' WHERE public_seller.id=p.seller_profile_id) and (@store is null or p.store_id=@store)
            order by p.published_at desc,p.id limit 100;
            """;
        command.Parameters.Add("store", NpgsqlTypes.NpgsqlDbType.Uuid).Value = (object?)storeId ?? DBNull.Value;
        var rows = new List<object>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) {var id=reader.GetGuid(0);rows.Add(new { id,storeId=reader.GetGuid(1),sectionId=reader.IsDBNull(2)?(Guid?)null:reader.GetGuid(2),title=reader.GetString(3),description=reader.GetString(4),price=reader.GetDecimal(5),quantity=reader.GetInt32(6),createdAt=reader.GetDateTime(7),seller=reader.GetString(8),category=reader.GetString(9),imageUrl=reader.IsDBNull(10)?null:$"/api/trove/products/{id}/images/{reader.GetGuid(10)}",mediaPath=reader.IsDBNull(11)?null:reader.GetString(11),originalPrice=reader.GetDecimal(12),promotionLabel=reader.IsDBNull(13)?null:reader.GetString(13),promotionEndDate=reader.IsDBNull(14)?(DateOnly?)null:reader.GetFieldValue<DateOnly>(14),ratingCount=reader.GetInt64(15),ratingAverage=reader.IsDBNull(16)?(decimal?)null:reader.GetDecimal(16),hasVariants=reader.GetBoolean(17),variantPriceFrom=reader.IsDBNull(18)?(decimal?)null:reader.GetDecimal(18) });}
        return Results.Ok(rows);
    }

    private static async Task<IResult> Get(Guid id, ConflumixDatabase db, CancellationToken ct)
    {
        if (db.DataSource is null) return Results.Problem(statusCode: 503);
        await using var connection = await db.DataSource.OpenObservedConnectionAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            select p.id,p.store_id,p.section_id,p.title,p.description,coalesce(offer.price,p.price),
                   case when p.status='sold_out' then 0 else coalesce(variant_stock.quantity,p.stock_quantity) end,p.created_at,
                   s.name,coalesce(c.name,cc.name,'Uncategorized'),p.delivery_terms,p.cancellation_terms,p.return_terms,m.id,
                   p.price,offer.name,offer.end_date,
                   (seller.identity_status='accepted' and sp.verification_status in ('basic_verified_citizen','local_business_verified')),
                   rating.rating_count,rating.rating_average
            from app.product_listing p join app.store s on s.id=p.store_id and s.status='active' and s.mode='trove'
            join app.seller_profile seller on seller.id=p.seller_profile_id
            join app.seller_participation sp on sp.seller_profile_id=p.seller_profile_id and sp.mode='trove' and sp.status='active'
            left join ref.category c on c.id=p.category_id
            left join app.seller_custom_category cc on cc.id=p.custom_category_id
            left join lateral (select sum(v.stock_quantity)::integer as quantity from app.listing_variant v
              where v.listing_id=p.id and v.is_active having count(*)>0) variant_stock on true
            left join lateral (select media.id from app.product_media media join app.uploaded_asset asset
              on asset.id=media.asset_id and asset.deleted_at is null and asset.bucket='product-media'
              where media.listing_id=p.id and media.kind='image'
              order by media.is_primary desc,media.sort_order,media.id limit 1) m on true
            left join lateral (
                with candidate as (
                    select distinct promotion.id,promotion.name,promotion.end_date,
                        round(case when promotion.discount_type='percentage'
                            then p.price*(1-promotion.discount_value/100)
                            else p.price-promotion.discount_value end,0) as price
                    from app.promotion promotion
                    join app.promotion_scope scope on scope.promotion_id=promotion.id and scope.store_id=p.store_id
                    where promotion.store_id=p.store_id and promotion.enabled
                      and (now() at time zone 'Asia/Karachi')::date between promotion.start_date and promotion.end_date
                      and (scope.product_listing_id=p.id or scope.category_id=p.category_id)
                      and p.price>0 and (promotion.discount_type<>'fixed' or promotion.discount_value<p.price)
                ) select name,end_date,price from candidate where (select count(*) from candidate)=1
            ) offer on true
            left join lateral (select count(*)::bigint rating_count,round(avg(r.rating)::numeric,1) rating_average
                from app.review r where r.mode='trove' and r.status='published'
                  and r.product_listing_id=p.id) rating on true
            where p.id=@id AND p.published_at IS NOT NULL AND EXISTS(SELECT 1 FROM app.seller_profile public_seller JOIN app.app_user public_owner ON public_owner.id=public_seller.user_id AND public_owner.status='active' WHERE public_seller.id=p.seller_profile_id) and p.status in ('published','sold_out');
            """;
        command.Parameters.AddWithValue("id",id);
        object product;
        await using (var reader = await command.ExecuteReaderAsync(ct))
        {
            if (!await reader.ReadAsync(ct)) return Results.NotFound();
            product = new { id,storeId=reader.GetGuid(1),sectionId=reader.IsDBNull(2)?(Guid?)null:reader.GetGuid(2),title=reader.GetString(3),description=reader.GetString(4),price=reader.GetDecimal(5),quantity=reader.GetInt32(6),createdAt=reader.GetDateTime(7),seller=reader.GetString(8),category=reader.GetString(9),delivery=reader.IsDBNull(10)?null:reader.GetString(10),cancellation=reader.IsDBNull(11)?null:reader.GetString(11),returns=reader.IsDBNull(12)?null:reader.GetString(12),imageUrl=reader.IsDBNull(13)?null:$"/api/trove/products/{id}/images/{reader.GetGuid(13)}",originalPrice=reader.GetDecimal(14),promotionLabel=reader.IsDBNull(15)?null:reader.GetString(15),promotionEndDate=reader.IsDBNull(16)?(DateOnly?)null:reader.GetFieldValue<DateOnly>(16),verifiedSeller=reader.GetBoolean(17),ratingCount=reader.GetInt64(18),ratingAverage=reader.IsDBNull(19)?(decimal?)null:reader.GetDecimal(19) };
        }
        await using var details = connection.CreateCommand();
        details.CommandText = """
            select 'image' as kind, m.id::text as key, null::text as value, m.sort_order as position
            from app.product_media m join app.uploaded_asset asset on asset.id=m.asset_id
              and asset.deleted_at is null and asset.bucket='product-media'
            where m.listing_id=@id and m.kind='image'
            union all
            select 'attribute', v.definition_label, v.value::text, 0
            from app.product_attribute_value v where v.listing_id=@id
            order by kind desc, position, key;
            """;
        details.Parameters.AddWithValue("id", id);
        var images = new List<string>();
        var attributes = new List<object>();
        await using (var detailReader = await details.ExecuteReaderAsync(ct))
        while (await detailReader.ReadAsync(ct))
        {
            if (detailReader.GetString(0) == "image") images.Add($"/api/trove/products/{id}/images/{detailReader.GetString(1)}");
            else if (!detailReader.IsDBNull(2)) attributes.Add(new { label=detailReader.GetString(1), value=JsonAttributeValues.Caption(JsonSerializer.Deserialize<JsonElement>(detailReader.GetString(2))) });
        }
        foreach(var field in await ListingSpecifications.Read(connection,null,id,ct))if(!JsonAttributeValues.Missing(field.Value))attributes.Add(new{label=field.Label,value=JsonAttributeValues.Caption(field.Value)});
        var variants=new List<object>();
        await using(var options=new NpgsqlCommand("SELECT id,label,price,stock_quantity FROM app.listing_variant WHERE listing_id=@id AND is_active ORDER BY label,id",connection)){
            options.Parameters.AddWithValue("id",id);await using var r=await options.ExecuteReaderAsync(ct);
            while(await r.ReadAsync(ct))variants.Add(new{id=r.GetGuid(0),label=r.GetString(1),price=r.GetDecimal(2),stock=r.GetInt32(3)});
        }
        return Results.Ok(new { product, images, attributes, variants });
    }

    private static async Task<IResult> Image(Guid id, Guid mediaId, ConflumixDatabase db, IConfiguration config,
        IHttpClientFactory clients, HttpContext context, CancellationToken ct)
    {
        if (db.DataSource is null) return Results.Problem(statusCode:503);
        string path,mime;
        await using (var connection=await db.DataSource.OpenObservedConnectionAsync(ct)) {
        await using var command=connection.CreateCommand();
        command.CommandText="""
            select a.object_path,a.mime_type from app.product_media m
            join app.uploaded_asset a on a.id=m.asset_id and a.deleted_at is null and a.bucket='product-media'
            join app.product_listing p on p.id=m.listing_id and p.status in ('published','sold_out')
            join app.store s on s.id=p.store_id and s.status='active'
            join app.seller_participation sp on sp.seller_profile_id=p.seller_profile_id and sp.mode='trove' and sp.status='active'
            where p.id=@id AND p.published_at IS NOT NULL AND EXISTS(SELECT 1 FROM app.seller_profile public_seller JOIN app.app_user public_owner ON public_owner.id=public_seller.user_id AND public_owner.status='active' WHERE public_seller.id=p.seller_profile_id) and m.id=@media;
            """;
        command.Parameters.AddWithValue("id",id);command.Parameters.AddWithValue("media",mediaId);
        await using var reader=await command.ExecuteReaderAsync(ct);
        if(!await reader.ReadAsync(ct))return Results.NotFound();
        path=reader.GetString(0);mime=reader.GetString(1);
        } // Release the reader/connection before awaiting remote Storage bytes.
        if(!SellerDocumentVerifier.ValidObjectPath(path)||mime is not ("image/jpeg" or "image/png" or "image/webp"))return Results.NotFound();
        var key=config.GetSection(SupabaseOptions.SectionName).Get<SupabaseOptions>()?.SecretKey;
        var url=config["Supabase:Url"];
        if(string.IsNullOrWhiteSpace(key)||!Uri.TryCreate(url,UriKind.Absolute,out var project)||project.Scheme!=Uri.UriSchemeHttps)return Results.Problem(statusCode:503);
        using var request=new HttpRequestMessage(HttpMethod.Get,$"{url!.TrimEnd('/')}/storage/v1/object/product-media/{path}");
        request.Headers.Add("apikey",key);request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",key);
        using var response=await clients.CreateClient().SendAsync(request,HttpCompletionOption.ResponseHeadersRead,ct);
        if(!response.IsSuccessStatusCode)return Results.NotFound();
        var bytes=await response.Content.ReadAsByteArrayAsync(ct);
        if(bytes.Length is < 1 or > 5242880)return Results.NotFound();
        context.Response.Headers.XContentTypeOptions="nosniff";
        context.Response.Headers.CacheControl="public, max-age=60";
        return Results.File(bytes,mime);
    }
}
