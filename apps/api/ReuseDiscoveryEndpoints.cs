using System.Text.Json;
using System.Net.Http.Json;
using Npgsql;
using NpgsqlTypes;

namespace Conflumix.Api;

public static class ReuseDiscoveryEndpoints
{
    public static void MapReuseDiscoveryEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/reuse/discovery", Search);
        app.MapGet("/api/reuse/discovery/categories", Categories);
        app.MapGet("/api/reuse/discovery/attributes", Attributes);
        app.MapGet("/api/reuse/listings/{id:guid}/related", Related);
    }

    private const string Eligible = """
        from app.reuse_listing l
        left join app.seller_profile seller on seller.id=l.seller_profile_id
        left join app.seller_participation participation on participation.seller_profile_id=seller.id
            and participation.mode='reuse' and participation.status='active'
        left join app.store store on store.seller_profile_id=seller.id and store.mode='reuse' and store.status='active'
        left join app.app_user personal on personal.id=l.owner_user_id and personal.status='active'
        left join app.user_profile profile on profile.user_id=personal.id
        left join app.user_setting settings on settings.user_id=personal.id
        left join ref.category category on category.id=l.category_id and category.mode='reuse' and category.is_active
        left join app.seller_custom_category custom on custom.id=l.custom_category_id and custom.is_active
        left join ref.locality locality on locality.id=l.locality_id
        left join lateral (select m.id from app.reuse_media m
            join app.uploaded_asset a on a.id=m.asset_id and a.deleted_at is null and a.bucket='product-media' and a.mime_type like 'image/%'
            where m.listing_id=l.id order by m.is_primary desc,m.sort_order,m.id limit 1) media on true
        left join lateral (select h.asking_price from app.reuse_price_history h
            where h.listing_id=l.id and h.asking_price>l.asking_price
            order by h.changed_at desc,h.id desc limit 1) previous on true
        where l.status='active' AND l.published_at IS NOT NULL and (personal.id is not null or
          (seller.id is not null and participation.id is not null and store.id is not null AND EXISTS(SELECT 1 FROM app.app_user seller_account WHERE seller_account.id=seller.user_id AND seller_account.status='active')))
          and (category.id is not null or custom.id is not null)
        """;

    internal static async Task<IResult> Search(HttpRequest request, ConflumixDatabase db,
        IHttpClientFactory clients, IConfiguration config, CancellationToken ct)
    {
        var query=request.Query;
        string? Get(string key)=>query.TryGetValue(key,out var value)?value.ToString().Trim():null;
        var q=Get("q");var category=Get("category");var condition=Get("condition");
        var classification=Get("classification");var sellerType=Get("sellerType");
        var locality=Get("locality");var availability=Get("availability");
        var pathway=Get("pathway");var region=Get("region");var city=Get("city");
        var attribute=Get("attribute");var attributeId=Get("attributeId");var attributeValue=Get("attributeValue");
        var brand=Get("brand");var model=Get("model");var negotiable=Get("negotiable");var reduced=Get("reduced");
        var sort=Get("sort")??"newest";
        var minText=Get("min");var maxText=Get("max");var pageText=Get("page");var sizeText=Get("pageSize");
        var minOk=decimal.TryParse(minText,System.Globalization.NumberStyles.Number,
            System.Globalization.CultureInfo.InvariantCulture,out var minValue);
        var maxOk=decimal.TryParse(maxText,System.Globalization.NumberStyles.Number,
            System.Globalization.CultureInfo.InvariantCulture,out var maxValue);
        var allowed=new HashSet<string>(StringComparer.Ordinal){"q","category","condition","classification","sellerType",
            "locationId","locality","availability","attribute","attributeId","attributeValue","brand","model","negotiable",
            "reduced","sort","min","max","page","pageSize","pathway","region","city","specificationId","specificationMin","specificationMax","specificationUnit"};
        if(query.Count>26 || !SpecificationRange.TryParse(query,out _) || query.Any(x=>x.Value.Count!=1||!allowed.Contains(x.Key)) ||
            new[]{q,category,locality,attribute,attributeValue,brand,model}.Any(x=>x?.Length>120) ||
            pathway is not (null or "personal" or "professional") || region?.Length>80 || city?.Length>80 ||
            (attributeId is not null && !Guid.TryParse(attributeId,out _)) ||
            ((attributeId is null) != (attributeValue is null)) ||
            negotiable is not (null or "" or "true" or "false") ||
            reduced is not (null or "" or "true") ||
            condition is not (null or "" or "new" or "like_new" or "good" or "fair" or "needs_repair" or "refurbished") ||
            classification is not (null or "" or "pre_owned" or "refurbished" or "surplus") ||
            sellerType is not (null or "" or "individual" or "local_business" or "refurbishment_shop" or "secondary_dealer" or "lot_importer" or "used_vehicle_property_dealer") ||
            availability is not (null or "" or "available" or "temporarily_unavailable" or "unavailable") ||
            sort is not ("newest" or "price-low" or "price-high" or "price-reduced") ||
            (minText is not null && (!minOk || minValue<0)) ||
            (maxText is not null && (!maxOk || maxValue<0)) ||
            (minOk && maxOk && minValue>maxValue) ||
            (pageText is not null && (!int.TryParse(pageText,out var p)||p<1||p>10000)) ||
            (sizeText is not null && (!int.TryParse(sizeText,out var s)||s<1||s>48)))
            return Results.BadRequest(new{error="Invalid RELAY discovery filters."});
        var page=pageText is null?1:int.Parse(pageText);var size=sizeText is null?12:int.Parse(sizeText);
        if(db.DataSource is null)return Results.Problem(statusCode:503);
        const string sql="""
            with eligible as (
              select l.id,l.title,l.asking_price,l.condition,l.classification,l.availability,
                     l.negotiable,l.created_at,l.published_at,coalesce(category.name,custom.name,'Uncategorized') as category,
                     l.location_id,l.locality_id,(SELECT p.name FROM ref.geo_location g JOIN ref.geo_location p ON p.id=g.admin_parent_id WHERE g.id=l.location_id) location_context,coalesce((SELECT name FROM ref.geo_location WHERE id=l.location_id),l.community_area,l.community_city,locality.name) as locality,
                     coalesce(store.name,case when settings.public_profile_enabled then profile.display_name end,'Individual Seller') as seller_name,
                     case when personal.id is not null then 'individual' else seller.seller_type end as seller_type,
                     case when personal.id is not null then 'personal' else 'professional' end as seller_pathway,
                     media.id as media_id,
                     previous.asking_price as previous_price,l.description,l.quantity,store.id as store_id,
                     CASE WHEN settings.public_profile_enabled THEN personal.id END AS public_seller,
                     settings.public_profile_enabled AND EXISTS(SELECT 1 FROM app.uploaded_asset avatar WHERE avatar.id=profile.avatar_asset_id AND avatar.owner_user_id=personal.id AND avatar.bucket='forge-profile-media' AND avatar.purpose='profile_avatar' AND avatar.deleted_at IS NULL) AS public_photo
            """+"\n"+Eligible+"\n"+"""
              and (@q is null or l.title ilike @pattern or l.description ilike @pattern
                or store.name ilike @pattern or category.name ilike @pattern or custom.name ilike @pattern
                or l.brand ilike @pattern or l.model ilike @pattern or locality.name ilike @pattern
                or l.community_city ilike @pattern or l.community_area ilike @pattern
                or exists(select 1 from jsonb_each_text(l.attributes) a where a.value ilike @pattern))
              and (@category is null or category.name=@category or custom.name=@category)
              and (@pathway is null or (@pathway='personal' and personal.id is not null)
                or (@pathway='professional' and seller.id is not null))
              and (@region is null or l.community_region=@region)
              and (@city is null or l.community_city ilike @city)
              and (@condition is null or l.condition=@condition)
              and (@classification is null or l.classification=@classification)
              and (@seller_type is null or case when personal.id is not null then 'individual' else seller.seller_type end=@seller_type)
              and (@locality is null or locality.name=@locality or l.community_city=@locality or l.community_area=@locality)
              and (@availability is null or l.availability=@availability)
              and (@attribute is null or exists (select 1 from jsonb_each_text(l.attributes) attribute
                where attribute.value ilike @attribute_pattern))
              and (@attribute_id is null or (l.attributes ->> @attribute_id)=@attribute_value)
              and (@brand is null or l.brand ilike @brand_pattern)
              and (@model is null or l.model ilike @model_pattern)
              and (@negotiable is null or l.negotiable=@negotiable)
              and (not @reduced or previous.asking_price is not null)
              and (@min is null or l.asking_price>=@min)
              and (@max is null or l.asking_price<=@max)
            ), totals as (select count(*)::bigint as total,array_agg(id) as ids,array_agg(asking_price) as prices from eligible),
            ranked as (select *,row_number() over(order by
              case when @sort='price-low' then asking_price end asc nulls last,
              case when @sort='price-high' then asking_price end desc nulls last,
              case when @sort='price-reduced' then coalesce(previous_price-asking_price,0) end desc nulls last,
              published_at desc nulls last,id desc) as row_number from eligible)
            select totals.total,totals.ids,totals.prices,r.id,r.title,r.asking_price,r.condition,r.classification,
              r.availability,r.negotiable,r.created_at,r.category,r.locality,r.seller_name,r.seller_type,
              r.media_id,r.previous_price,r.seller_pathway,r.description,r.quantity,r.store_id,r.public_seller,r.public_photo,r.published_at,r.location_id,r.locality_id,r.location_context from totals left join ranked r
              on r.row_number>@offset and r.row_number<=@offset+@size order by r.row_number;
            """;
        var items=new List<object>();long total=0;Guid[] ids=[];decimal[] prices=[];
        {
        await using var connection=await db.DataSource.OpenObservedConnectionAsync(ct);
        await using var command=new NpgsqlCommand(GeographicScope.InsertPredicate(sql,"and (@locality is null or locality.name=@locality or l.community_city=@locality or l.community_area=@locality)","l"),connection);
        command.CommandText=SpecificationRange.Insert(command.CommandText,"and (@locality is null or locality.name=@locality or l.community_city=@locality or l.community_area=@locality)",SpecificationRange.Reuse("l"));
        if(!SpecificationRange.Bind(query,command))return Results.BadRequest(new{error="Invalid numeric specification filter."});
        if(!GeographicScope.Bind(request.Query,command))return Results.BadRequest();
        if(!await GeographicScope.Valid(command,ct))return Results.NotFound(new{error="Unknown or retired location."});
        static void T(NpgsqlCommand cmd,string name,string? value)=>cmd.Parameters.Add(name,NpgsqlDbType.Text).Value=string.IsNullOrWhiteSpace(value)?DBNull.Value:value;
        T(command,"q",q);
        var escaped=q?.Replace("\\","\\\\").Replace("%","\\%").Replace("_","\\_");
        T(command,"pattern",escaped is null?null:$"%{escaped}%");
        T(command,"category",category);T(command,"condition",condition);T(command,"classification",classification);
        T(command,"pathway",pathway);T(command,"region",region);T(command,"city",city);
        T(command,"seller_type",sellerType);T(command,"locality",locality);T(command,"availability",availability);
        T(command,"attribute",attribute);T(command,"attribute_pattern",attribute is null?null:$"%{attribute.Replace("%","\\%").Replace("_","\\_")}%");
        T(command,"attribute_id",attributeId);T(command,"attribute_value",attributeValue);
        T(command,"brand",brand);T(command,"model",model);
        T(command,"brand_pattern",brand is null?null:$"%{brand.Replace("%","\\%").Replace("_","\\_")}%");
        T(command,"model_pattern",model is null?null:$"%{model.Replace("%","\\%").Replace("_","\\_")}%");
        command.Parameters.Add("negotiable",NpgsqlDbType.Boolean).Value=negotiable is null?DBNull.Value:negotiable=="true";
        command.Parameters.AddWithValue("reduced",reduced=="true");
        command.Parameters.Add("min",NpgsqlDbType.Numeric).Value=minOk?minValue:DBNull.Value;
        command.Parameters.Add("max",NpgsqlDbType.Numeric).Value=maxOk?maxValue:DBNull.Value;
        command.Parameters.AddWithValue("sort",sort);command.Parameters.AddWithValue("offset",(page-1)*size);command.Parameters.AddWithValue("size",size);
        await using(var reader=await command.ExecuteReaderAsync(ct))
            while(await reader.ReadAsync(ct))
            {
                total=reader.GetInt64(0);ids=reader.IsDBNull(1)?[]:reader.GetFieldValue<Guid[]>(1);
                prices=reader.IsDBNull(2)?[]:reader.GetFieldValue<decimal[]>(2);
                if(reader.IsDBNull(3))continue;
                var id=reader.GetGuid(3);
                items.Add(new{id,title=reader.GetString(4),askingPrice=reader.GetDecimal(5),
                    condition=reader.GetString(6),classification=reader.GetString(7),availability=reader.GetString(8),
                    negotiable=reader.GetBoolean(9),createdAt=reader.GetDateTime(10),category=reader.GetString(11),
                    locality=reader.IsDBNull(12)?"":reader.GetString(12),sellerName=reader.GetString(13),
                    sellerType=reader.GetString(14),imageUrl=reader.IsDBNull(15)?null:$"/api/reuse/listings/{id}/images/{reader.GetGuid(15)}",
                    previousAskingPrice=reader.IsDBNull(16)?(decimal?)null:reader.GetDecimal(16),
                    sellerPathway=reader.GetString(17),description=reader.GetString(18),quantity=reader.GetString(8)=="available"?reader.GetInt32(19):0,storeId=reader.IsDBNull(20)?(Guid?)null:reader.GetGuid(20),sellerUserId=reader.IsDBNull(21)?(Guid?)null:reader.GetGuid(21),sellerPhotoUrl=!reader.IsDBNull(21)&&!reader.IsDBNull(22)&&reader.GetBoolean(22)?$"/api/reuse/personal-sellers/{reader.GetGuid(21)}/photo":null,publishedAt=reader.GetDateTime(23),locationId=reader.IsDBNull(24)?(Guid?)null:reader.GetGuid(24),localityId=reader.IsDBNull(25)?(Guid?)null:reader.GetGuid(25),locationContext=reader.IsDBNull(26)?null:reader.GetString(26)});
            }
        }
        object analysis=new{status="service_unavailable"};
        if(total==0)analysis=new{status="no_data"};
        else if(Uri.TryCreate(config["Analytics:BaseUrl"],UriKind.Absolute,out var uri) && uri.Scheme is "http" or "https")
        {
            try
            {
                using var response=await clients.CreateClient(ProductionDeployment.AnalyticsClient).PostAsJsonAsync(new Uri(uri,"/v1/reuse/browse-analysis"),
                    new{items=prices.Select((price,index)=>new{id=ids[index].ToString(),askingPrice=price,currency="PKR"})},ct);
                if(response.IsSuccessStatusCode)
                    analysis=await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>(cancellationToken:ct);
            }
            catch(HttpRequestException){}catch(System.Text.Json.JsonException){}catch(TaskCanceledException) when(!ct.IsCancellationRequested){}
        }
        return Results.Ok(new{items,total,page,pageSize=size,analysis});
    }

    private static async Task<IResult> Categories(HttpRequest request,string? pathway, ConflumixDatabase db,CancellationToken ct)
    {
        if(pathway is not (null or "personal" or "professional")) return Results.BadRequest(new{error="Invalid listing pathway."});
        if(db.DataSource is null)return Results.Problem(statusCode:503);
        await using var connection=await db.DataSource.OpenObservedConnectionAsync(ct);
        await using var command=new NpgsqlCommand("WITH listed AS (SELECT DISTINCT l.id,l.category_id "+Eligible+" AND "+GeographicScope.Predicate("l")+"""
            AND (@pathway IS NULL OR (@pathway='personal' AND l.owner_user_id IS NOT NULL)
              OR (@pathway='professional' AND l.seller_profile_id IS NOT NULL)))
            SELECT category.name,count(l.id)::bigint FROM ref.category category
            LEFT JOIN listed l ON l.category_id=category.id
            WHERE category.mode='reuse' AND category.is_active AND category.parent_id IS NULL
            GROUP BY category.id,category.name,category.sort_order ORDER BY category.sort_order,category.name
            """,connection);
        if(!GeographicScope.Bind(request.Query,command))return Results.BadRequest(new{error="Invalid location identifier."});
        if(!await GeographicScope.Valid(command,ct))return Results.NotFound(new{error="Unknown or retired location."});
        command.Parameters.Add("pathway",NpgsqlDbType.Text).Value=pathway is null?DBNull.Value:pathway;
        var result=new List<object>();await using var reader=await command.ExecuteReaderAsync(ct);
        while(await reader.ReadAsync(ct))result.Add(new{name=reader.GetString(0),count=reader.GetInt64(1)});
        return Results.Ok(result);
    }

    private static async Task<IResult> Attributes(HttpRequest request,string? category,string? pathway,ConflumixDatabase db,CancellationToken ct)
    {
        if(string.IsNullOrWhiteSpace(category)||category.Length>120)return Results.BadRequest(new{error="Choose a category."});
        if(pathway is not (null or "personal" or "professional"))return Results.BadRequest(new{error="Invalid listing pathway."});
        if(db.DataSource is null)return Results.Problem(statusCode:503);
        await using var connection=await db.DataSource.OpenObservedConnectionAsync(ct);
        await using var command=new NpgsqlCommand(GeographicScope.InsertPredicate("""
            select distinct d.id,d.label,d.data_type,l.attributes ->> d.id::text as value,(l.attributes->d.id::text)::text AS raw_value,
              d.validation->'typed'->>'type' AS numeric_type,(d.validation->'typed'->'units')::text AS units
            from ref.category_attribute_definition d
            join ref.category c on c.id=d.category_id and c.mode='reuse' and c.is_active
            join app.reuse_listing l on l.category_id=c.id and l.status='active' AND l.published_at IS NOT NULL
            left join app.seller_participation p on p.seller_profile_id=l.seller_profile_id
              and p.mode='reuse' and p.status='active'
            left join app.store s on s.seller_profile_id=l.seller_profile_id
              and s.mode='reuse' and s.status='active'
            left join app.app_user personal on personal.id=l.owner_user_id and personal.status='active'
            where c.name=@category and d.is_active and (personal.id is not null or (p.id is not null and s.id is not null AND EXISTS(SELECT 1 FROM app.seller_profile owner_profile JOIN app.app_user owner_account ON owner_account.id=owner_profile.user_id AND owner_account.status='active' WHERE owner_profile.id=l.seller_profile_id)))
              and (@pathway is null or (@pathway='personal' and personal.id is not null)
                or (@pathway='professional' and s.id is not null))
              and l.attributes ? d.id::text
              and length(l.attributes ->> d.id::text) between 1 and 120
            order by d.label,d.id,value limit 250
            ""","and l.attributes ? d.id::text","l"),connection);
        if(!GeographicScope.Bind(request.Query,command))return Results.BadRequest();if(!await GeographicScope.Valid(command,ct))return Results.NotFound();
        command.Parameters.AddWithValue("category",category.Trim());
        command.Parameters.Add("pathway",NpgsqlDbType.Text).Value=pathway is null?DBNull.Value:pathway;
        var values=new List<object>();await using var reader=await command.ExecuteReaderAsync(ct);
        while(await reader.ReadAsync(ct))values.Add(new{id=reader.GetGuid(0),label=reader.GetString(1),
            type=reader.GetString(2),value=reader.GetString(3),displayValue=JsonAttributeValues.Caption(JsonSerializer.Deserialize<JsonElement>(reader.GetString(4))),numericType=reader.IsDBNull(5)?null:reader.GetString(5),units=reader.IsDBNull(6)?Array.Empty<string>():JsonSerializer.Deserialize<string[]>(reader.GetString(6))});
        return Results.Ok(values);
    }

    private static async Task<IResult> Related(Guid id,ConflumixDatabase db,CancellationToken ct)
    {
        if(db.DataSource is null)return Results.Problem(statusCode:503);
        await using var connection=await db.DataSource.OpenObservedConnectionAsync(ct);
        await using var command=new NpgsqlCommand("""
            select l.id,l.title,l.asking_price,l.condition,l.classification,l.availability,l.created_at,
              coalesce(c.name,cc.name,'Uncategorized'),coalesce(l.community_area,l.community_city,loc.name,''),
              coalesce(s.name,case when us.public_profile_enabled then up.display_name end,'Individual Seller'),
              case when personal.id is not null then 'individual' else sp.seller_type end,m.id,
              case when personal.id is not null then 'personal' else 'professional' end
            from app.reuse_listing l
            left join app.seller_profile sp on sp.id=l.seller_profile_id
            left join app.seller_participation p on p.seller_profile_id=sp.id and p.mode='reuse' and p.status='active'
            left join app.store s on s.seller_profile_id=sp.id and s.mode='reuse' and s.status='active'
            left join app.app_user personal on personal.id=l.owner_user_id and personal.status='active'
            left join app.user_profile up on up.user_id=personal.id
            left join app.user_setting us on us.user_id=personal.id
            left join ref.category c on c.id=l.category_id and c.mode='reuse' and c.is_active
            left join app.seller_custom_category cc on cc.id=l.custom_category_id and cc.is_active
            left join ref.locality loc on loc.id=l.locality_id
            left join lateral(select rm.id from app.reuse_media rm join app.uploaded_asset a on a.id=rm.asset_id
              and a.deleted_at is null and a.bucket='product-media' and a.mime_type like 'image/%' where rm.listing_id=l.id
              order by rm.is_primary desc,rm.sort_order,rm.id limit 1)m on true
            where l.status='active' AND l.published_at IS NOT NULL and (personal.id is not null or (p.id is not null and s.id is not null))
              and l.id<>@id and l.category_id=(select category_id from app.reuse_listing
              where id=@id and status='active')
              and (l.owner_user_id is not null)=(select owner_user_id is not null from app.reuse_listing where id=@id)
              order by l.published_at desc nulls last,l.id desc limit 4
            """,connection);
        command.Parameters.AddWithValue("id",id);var items=new List<object>();await using var reader=await command.ExecuteReaderAsync(ct);
        while(await reader.ReadAsync(ct)){var listingId=reader.GetGuid(0);items.Add(new{id=listingId,title=reader.GetString(1),askingPrice=reader.GetDecimal(2),
            condition=reader.GetString(3),classification=reader.GetString(4),availability=reader.GetString(5),
            createdAt=reader.GetDateTime(6),category=reader.GetString(7),locality=reader.GetString(8),sellerName=reader.GetString(9),
            sellerType=reader.GetString(10),imageUrl=reader.IsDBNull(11)?null:$"/api/reuse/listings/{listingId}/images/{reader.GetGuid(11)}",
            sellerPathway=reader.GetString(12)});}
        return Results.Ok(new{items});
    }
}
