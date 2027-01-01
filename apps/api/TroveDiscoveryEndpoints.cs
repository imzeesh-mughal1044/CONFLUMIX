using System.Text.Json;
using Npgsql;
using NpgsqlTypes;

namespace Conflumix.Api;

public static class TroveDiscoveryEndpoints
{
    public static void MapTroveDiscoveryEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/trove/discovery", Search);
        app.MapGet("/api/trove/discovery/categories", Categories);
        app.MapGet("/api/trove/discovery/facets", Facets);
    }

    internal static async Task<IResult> Search(
        HttpRequest request, ConflumixDatabase database, CancellationToken ct)
    {
        var args = request.Query;
        static string? Value(Microsoft.AspNetCore.Http.IQueryCollection query, string key) =>
            query.TryGetValue(key, out var value) ? value.ToString().Trim() : null;
        var q = Value(args, "q");
        if (q is not null) q = System.Text.RegularExpressions.Regex.Replace(q, @"\s+", " ");
        var category = Value(args, "category");
        var availability = Value(args, "availability");
        var seller = Value(args, "seller");
        var locality = Value(args, "locality");
        var attribute = Value(args, "attribute");
        var sort = Value(args, "sort") ?? (string.IsNullOrEmpty(q) ? "newest" : "relevance");
        var storeText = Value(args, "storeId");
        var sectionText = Value(args, "sectionId");
        var minText = Value(args, "min");
        var maxText = Value(args, "max");
        var pageText = Value(args, "page");
        var sizeText = Value(args, "pageSize");
        var promotionText = Value(args, "promotion");
        if (args.Count > 20 || args.Any(x => x.Value.Count != 1) || !SpecificationRange.TryParse(args,out _) ||
            new[] { q, category, seller, locality, attribute }.Any(x => x?.Length > 120) ||
            availability is not (null or "" or "in-stock" or "out-of-stock") ||
            sort is not ("newest" or "relevance" or "price-low" or "price-high" or "discount-high") ||
            promotionText is not (null or "" or "true") ||
            (storeText is not null && !Guid.TryParse(storeText, out _)) ||
            (sectionText is not null && !Guid.TryParse(sectionText, out _)) ||
            (sectionText is not null && storeText is null) ||
            (minText is not null && (!decimal.TryParse(minText, System.Globalization.NumberStyles.Number,
                System.Globalization.CultureInfo.InvariantCulture, out var minParsed) || minParsed < 0)) ||
            (maxText is not null && (!decimal.TryParse(maxText, System.Globalization.NumberStyles.Number,
                System.Globalization.CultureInfo.InvariantCulture, out var maxParsed) || maxParsed < 0)) ||
            (pageText is not null && (!int.TryParse(pageText, out var pageParsed) || pageParsed < 1 || pageParsed > 10000)) ||
            (sizeText is not null && (!int.TryParse(sizeText, out var sizeParsed) || sizeParsed < 1 || sizeParsed > 48)))
            return Results.BadRequest(new { error = "Invalid discovery filters." });
        var min = minText is null ? (decimal?)null : decimal.Parse(minText, System.Globalization.CultureInfo.InvariantCulture);
        var max = maxText is null ? (decimal?)null : decimal.Parse(maxText, System.Globalization.CultureInfo.InvariantCulture);
        if (min > max) return Results.BadRequest(new { error = "Minimum price exceeds maximum price." });
        var page = pageText is null ? 1 : int.Parse(pageText);
        var size = sizeText is null ? 12 : int.Parse(sizeText);
        if (database.DataSource is null) return Results.Problem(statusCode: 503);

        // All filters and rank expressions are static SQL. Only allowlisted sort modes affect ORDER BY.
        const string sql = """
            with recursive category_tree as (
              select id from ref.category where mode='trove' and is_active and name=@category
              union all
              select child.id from ref.category child join category_tree parent on child.parent_id=parent.id
              where child.mode='trove' and child.is_active
            ), eligible as (
              select p.id,p.store_id,p.section_id,p.title,p.description,p.price as original_price,
                     case when p.status='sold_out' then 0 else coalesce(variant_stock.quantity,p.stock_quantity) end as stock_quantity,
                     p.created_at,p.published_at,s.name as seller,
                     coalesce(c.name,cc.name) as category,coalesce((SELECT name FROM ref.geo_location WHERE id=p.location_id),loc.name) as locality,
                     media.id as media_id,offer.price as offer_price,offer.name as promotion_label,
                     offer.end_date as promotion_end_date,
                     (profile.identity_status='accepted' and sp.verification_status in
                       ('basic_verified_citizen','local_business_verified')) as verified_seller,
                     case when @q is null then 0
                          when lower(p.title)=lower(@q) then 100
                          when p.title ilike @pattern then 60
                          when c.name ilike @pattern or cc.name ilike @pattern then 40
                          when s.name ilike @pattern then 30
                          when exists (select 1 from app.product_attribute_value a
                            where a.listing_id=p.id and a.definition_key='brand' and a.value #>> '{}' ilike @pattern) then 25
                          when p.description ilike @pattern then 10 else 5 end as relevance
              from app.product_listing p
              join app.store s on s.id=p.store_id and s.status='active' and s.mode='trove'
              join app.seller_profile profile on profile.id=p.seller_profile_id
              join app.seller_participation sp on sp.seller_profile_id=p.seller_profile_id
                and sp.mode='trove' and sp.status='active'
              left join ref.category c on c.id=p.category_id and c.mode='trove' and c.is_active
              left join app.seller_custom_category cc on cc.id=p.custom_category_id and cc.is_active
              left join ref.locality loc on loc.id=p.locality_id
              left join lateral (select sum(v.stock_quantity)::integer as quantity from app.listing_variant v
                where v.listing_id=p.id and v.is_active having count(*)>0) variant_stock on true
              left join lateral (
                select m.id from app.product_media m join app.uploaded_asset a on a.id=m.asset_id
                  and a.deleted_at is null and a.bucket='product-media'
                where m.listing_id=p.id and m.kind='image' order by m.is_primary desc,m.sort_order,m.id limit 1
              ) media on true
              left join lateral (
                with candidate as (
                  select distinct promotion.id,promotion.name,promotion.end_date,
                    round(case when promotion.discount_type='percentage'
                      then p.price*(1-promotion.discount_value/100)
                      else p.price-promotion.discount_value end,0) as price
                  from app.promotion promotion join app.promotion_scope scope
                    on scope.promotion_id=promotion.id and scope.store_id=p.store_id
                  where promotion.store_id=p.store_id and promotion.enabled
                    and (now() at time zone 'Asia/Karachi')::date between promotion.start_date and promotion.end_date
                    and (scope.product_listing_id=p.id or scope.category_id=p.category_id)
                    and p.price>0 and (promotion.discount_type<>'fixed' or promotion.discount_value<p.price)
                ) select name,end_date,price from candidate where (select count(*) from candidate)=1
              ) offer on true
              where p.status in ('published','sold_out') AND p.published_at IS NOT NULL AND EXISTS(SELECT 1 FROM app.app_user owner_account WHERE owner_account.id=profile.user_id AND owner_account.status='active') and p.price is not null and p.stock_quantity is not null
                and (@store is null or p.store_id=@store)
                and (@section is null or p.section_id=@section)
                and (@category is null or p.category_id in (select id from category_tree) or cc.name=@category)
                and (@seller is null or s.name=@seller)
                and (@locality is null or loc.name=@locality)
                and (@availability is null or (@availability='in-stock' and p.status='published' and coalesce(variant_stock.quantity,p.stock_quantity)>0)
                     or (@availability='out-of-stock' and (p.status='sold_out' or coalesce(variant_stock.quantity,p.stock_quantity)=0)))
                and (@attribute is null or exists (select 1 from app.product_attribute_value a
                     where a.listing_id=p.id and ((a.value #>> '{}') ilike @attribute
                       or (jsonb_typeof(a.value)='array' and exists
                         (select 1 from jsonb_array_elements_text(a.value) v where v.value ilike @attribute)))))
                and (@q is null or p.title ilike @pattern or p.description ilike @pattern
                     or s.name ilike @pattern or c.name ilike @pattern or cc.name ilike @pattern
                     or exists (select 1 from app.product_attribute_value a where a.listing_id=p.id
                         and (a.definition_label ilike @pattern or a.value::text ilike @pattern)) OR EXISTS(SELECT 1 FROM jsonb_array_elements(CASE WHEN jsonb_typeof(p.attributes->'listingSpecs')='array' THEN p.attributes->'listingSpecs' ELSE '[]'::jsonb END) spec WHERE spec->>'label' ILIKE @pattern OR (spec->'value' #>> '{}') ILIKE @pattern))
            ), filtered as (
              select * from eligible where (@min is null or coalesce(offer_price,original_price)>=@min)
                and (@max is null or coalesce(offer_price,original_price)<=@max)
                and (not @promotion or offer_price is not null)
            ), ranked as (
              select filtered.*,row_number() over (order by
                case when @sort='relevance' then relevance end desc nulls last,
                case when @sort='price-low' then coalesce(offer_price,original_price) end asc nulls last,
                case when @sort='price-high' then coalesce(offer_price,original_price) end desc nulls last,
                case when @sort='discount-high' then original_price-coalesce(offer_price,original_price) end desc nulls last,
                published_at desc,id) as row_number
              from filtered
            ), total as (select count(*) as count from ranked)
            select f.id,f.store_id,f.section_id,f.title,f.description,
                   coalesce(f.offer_price,f.original_price) as price,f.stock_quantity,f.created_at,
                   f.seller,f.category,f.media_id,f.original_price,f.promotion_label,
                   f.promotion_end_date,f.locality,total.count,f.verified_seller,
                   rating.rating_count,rating.rating_average,
                   EXISTS(SELECT 1 FROM app.listing_variant v WHERE v.listing_id=f.id AND v.is_active),
                   (SELECT min(v.price) FROM app.listing_variant v WHERE v.listing_id=f.id AND v.is_active),f.published_at
            from total left join ranked f on f.row_number > @offset and f.row_number <= @offset+@size
            left join lateral (select count(*)::bigint rating_count,round(avg(r.rating)::numeric,1) rating_average
                from app.review r where r.mode='trove' and r.status='published'
                  and r.product_listing_id=f.id) rating on true
            order by f.row_number nulls last;
            """;
        await using var connection = await database.DataSource.OpenObservedConnectionAsync(ct);
        await using var command = new NpgsqlCommand(GeographicScope.InsertPredicate(sql,"and (@locality is null or loc.name=@locality)","p"), connection);
        command.CommandText=SpecificationRange.Insert(command.CommandText,"and (@locality is null or loc.name=@locality)",SpecificationRange.Trove("p"));
        if(!SpecificationRange.Bind(args,command))return Results.BadRequest(new{error="Invalid numeric specification filter."});
        if(!GeographicScope.Bind(request.Query,command))return Results.BadRequest();
        if(!await GeographicScope.Valid(command,ct))return Results.NotFound(new{error="Unknown or retired location."});
        static void TextParam(NpgsqlCommand command, string name, string? value) =>
            command.Parameters.Add(name, NpgsqlDbType.Text).Value = string.IsNullOrWhiteSpace(value) ? DBNull.Value : value;
        TextParam(command, "q", q);
        TextParam(command, "pattern", q is null ? null : "%" + q.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%");
        TextParam(command, "category", category); TextParam(command, "seller", seller);
        TextParam(command, "locality", locality); TextParam(command, "availability", availability);
        TextParam(command, "attribute", attribute);
        command.Parameters.Add("store", NpgsqlDbType.Uuid).Value = storeText is null ? DBNull.Value : Guid.Parse(storeText);
        command.Parameters.Add("section", NpgsqlDbType.Uuid).Value = sectionText is null ? DBNull.Value : Guid.Parse(sectionText);
        command.Parameters.Add("min", NpgsqlDbType.Numeric).Value = min is null ? DBNull.Value : min.Value;
        command.Parameters.Add("max", NpgsqlDbType.Numeric).Value = max is null ? DBNull.Value : max.Value;
        command.Parameters.AddWithValue("promotion", promotionText == "true");
        command.Parameters.AddWithValue("sort", sort);
        command.Parameters.AddWithValue("size", size);
        command.Parameters.AddWithValue("offset", (page - 1) * size);
        var items = new List<object>();
        long total = 0;
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            total = reader.GetInt64(15);
            if (reader.IsDBNull(0)) continue;
            var id = reader.GetGuid(0);
            items.Add(new { id, storeId=reader.GetGuid(1), sectionId=reader.IsDBNull(2)?(Guid?)null:reader.GetGuid(2),
                title=reader.GetString(3), description=reader.GetString(4), price=reader.GetDecimal(5),
                quantity=reader.GetInt32(6), createdAt=reader.GetDateTime(7), seller=reader.GetString(8),
                category=reader.GetString(9), imageUrl=reader.IsDBNull(10)?null:$"/api/trove/products/{id}/images/{reader.GetGuid(10)}",
                originalPrice=reader.GetDecimal(11), promotionLabel=reader.IsDBNull(12)?null:reader.GetString(12),
                promotionEndDate=reader.IsDBNull(13)?(DateOnly?)null:reader.GetFieldValue<DateOnly>(13),
                locality=reader.IsDBNull(14)?null:reader.GetString(14), verifiedSeller=reader.GetBoolean(16),
                ratingCount=reader.GetInt64(17),ratingAverage=reader.IsDBNull(18)?(decimal?)null:reader.GetDecimal(18),hasVariants=reader.GetBoolean(19),variantPriceFrom=reader.IsDBNull(20)?(decimal?)null:reader.GetDecimal(20),publishedAt=reader.GetDateTime(21) });
        }
        return Results.Ok(new { items, total, page, pageSize=size });
    }

    private static async Task<IResult> Categories(HttpRequest request,ConflumixDatabase database, CancellationToken ct)
    {
        if (database.DataSource is null) return Results.Problem(statusCode: 503);
        const string sql = """
            with recursive nodes as (
              select id,parent_id,name,slug,sort_order from ref.category where mode='trove' and is_active
            ), descendants as (
              select id as ancestor,id as descendant from nodes
              union all select d.ancestor,n.id from descendants d join nodes n on n.parent_id=d.descendant
            ), eligible as (
              select p.id,p.category_id from app.product_listing p
              join app.store s on s.id=p.store_id and s.status='active' and s.mode='trove'
              join app.seller_participation sp on sp.seller_profile_id=p.seller_profile_id
                and sp.mode='trove' and sp.status='active'
              where p.status in ('published','sold_out') AND p.published_at IS NOT NULL
            )
            select c.id,c.parent_id,c.name,c.slug,count(e.id)::bigint
            from nodes c left join descendants d on d.ancestor=c.id
            left join eligible e on e.category_id=d.descendant
            group by c.id,c.parent_id,c.name,c.slug,c.sort_order
            order by c.sort_order,c.name,c.id;
            """;
        await using var connection = await database.DataSource.OpenObservedConnectionAsync(ct);
        await using var command = new NpgsqlCommand(GeographicScope.InsertPredicate(sql,"where p.status in ('published','sold_out') AND p.published_at IS NOT NULL","p"), connection);
        if(!GeographicScope.Bind(request.Query,command))return Results.BadRequest(new{error="Invalid location identifier."});
        if(!await GeographicScope.Valid(command,ct))return Results.NotFound(new{error="Unknown or retired location."});
        var categories = new List<object>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) categories.Add(new { id=reader.GetGuid(0),
            parentId=reader.IsDBNull(1)?(Guid?)null:reader.GetGuid(1),name=reader.GetString(2),
            slug=reader.GetString(3),productCount=reader.GetInt64(4) });
        return Results.Ok(categories);
    }

    private static async Task<IResult> Facets(HttpRequest request,string? category, ConflumixDatabase database, CancellationToken ct)
    {
        category = category?.Trim();
        if (category?.Length > 120) return Results.BadRequest(new { error = "Invalid category." });
        if (database.DataSource is null) return Results.Problem(statusCode: 503);
        await using var connection = await database.DataSource.OpenObservedConnectionAsync(ct);
        await using(var check=new NpgsqlCommand("SELECT 1",connection)){if(!GeographicScope.Bind(request.Query,check))return Results.BadRequest();if(!await GeographicScope.Valid(check,ct))return Results.NotFound();}
        const string sellersSql = """
            select distinct s.name from app.product_listing p join app.store s on s.id=p.store_id
            join app.seller_participation sp on sp.seller_profile_id=p.seller_profile_id
              and sp.mode='trove' and sp.status='active'
            where p.status in ('published','sold_out') AND p.published_at IS NOT NULL AND EXISTS(SELECT 1 FROM app.seller_profile owner_profile JOIN app.app_user owner_account ON owner_account.id=owner_profile.user_id AND owner_account.status='active' WHERE owner_profile.id=p.seller_profile_id) and s.status='active' and s.mode='trove'
            order by s.name limit 100;
            """;
        var sellers = new List<string>();
        await using (var command = new NpgsqlCommand(GeographicScope.InsertPredicate(sellersSql,"and s.mode='trove'","p"), connection)){GeographicScope.Bind(request.Query,command);await using var reader=await command.ExecuteReaderAsync(ct);while(await reader.ReadAsync(ct))sellers.Add(reader.GetString(0));}
        const string attributesSql = """
            select distinct a.definition_label,a.definition_type,v.value #>> '{}' AS value,v.value::text AS raw_value,
              coalesce(a.standard_attribute_id,a.custom_attribute_id) AS definition_id,
              coalesce(d.validation,custom.validation)->'typed'->>'type' AS numeric_type,
              (coalesce(d.validation,custom.validation)->'typed'->'units')::text AS units
            from app.product_listing p join app.store s on s.id=p.store_id and s.status='active' and s.mode='trove'
            join app.seller_participation sp on sp.seller_profile_id=p.seller_profile_id
              and sp.mode='trove' and sp.status='active'
            left join ref.category c on c.id=p.category_id
            left join app.seller_custom_category cc on cc.id=p.custom_category_id
            join app.product_attribute_value a on a.listing_id=p.id
            left join ref.category_attribute_definition d on d.id=a.standard_attribute_id and d.is_active
            left join app.seller_custom_attribute_definition custom on custom.id=a.custom_attribute_id and custom.is_active
            cross join lateral jsonb_array_elements(case when jsonb_typeof(a.value)='array'
              then a.value else jsonb_build_array(a.value) end) v
            where p.status in ('published','sold_out') AND p.published_at IS NOT NULL AND EXISTS(SELECT 1 FROM app.seller_profile owner_profile JOIN app.app_user owner_account ON owner_account.id=owner_profile.user_id AND owner_account.status='active' WHERE owner_profile.id=p.seller_profile_id) and (@category is null or c.name=@category or cc.name=@category)
              and length(v.value #>> '{}') between 1 and 120
            order by 1,2,3,5 limit 300;
            """;
        var attributes = new List<object>();
        await using (var command = new NpgsqlCommand(GeographicScope.InsertPredicate(attributesSql,"and (@category is null or c.name=@category or cc.name=@category)","p"), connection))
        {
            GeographicScope.Bind(request.Query,command);command.Parameters.Add("category", NpgsqlDbType.Text).Value = string.IsNullOrWhiteSpace(category) ? DBNull.Value : category;
            await using var reader = await command.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct)) attributes.Add(new { label=reader.GetString(0), type=reader.GetString(1), value=reader.GetString(2),displayValue=JsonAttributeValues.Caption(JsonSerializer.Deserialize<JsonElement>(reader.GetString(3))),id=reader.GetGuid(4),numericType=reader.IsDBNull(5)?null:reader.GetString(5),units=reader.IsDBNull(6)?Array.Empty<string>():JsonSerializer.Deserialize<string[]>(reader.GetString(6)) });
        }
        return Results.Ok(new { sellers, attributes });
    }
}
