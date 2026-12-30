using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http.HttpResults;
using Npgsql;

namespace Conflumix.Api;

/// <summary>Bounded federation of existing public readers; no new visibility policy or HTTP self-call.</summary>
public static class UnifiedDiscoveryEndpoints
{
    private static readonly JsonSerializerOptions Json = JsonSerializerOptions.Web;
    private static readonly string[] Modes = ["new-products", "reuse", "tasks", "donations"];
    public static void MapUnifiedDiscoveryEndpoints(this IEndpointRouteBuilder app) {
        app.MapGet("/api/discovery", Search).RequireRateLimiting("seller");
        app.MapGet("/api/discovery/references", References).RequireRateLimiting("seller");
    }

    public sealed record Card(string Id,string Mode,string Title,string Description,string Category,
        string Locality,DateTimeOffset CreatedAt,string Status,string Visual,string Href,string? Image,
        decimal? Price,string? Seller,string? SellerHref,decimal? Quantity,string? Condition,
        decimal? Budget,string? Skill,string? WorkStyle,string? Organization,string? Unit,
        decimal? Received,decimal? Required,int Urgency,long? RatingCount,decimal? RatingAverage,
        string? SellerLogo,bool HasVariants,decimal? VariantPriceFrom,string? Publisher,string? Deadline,Guid? LocationId=null,double? DistanceKm=null);

    private static async Task<IResult> References(ConflumixDatabase db,CancellationToken ct)
    {
        if(db.DataSource is null)return Results.Problem(statusCode:503,title:"Discovery references unavailable");
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);
        await using var q=new NpgsqlCommand("""
            SELECT jsonb_build_object('localities',coalesce((SELECT jsonb_agg(jsonb_build_object('id',id,'name',name,'slug',slug,'city',city) ORDER BY name,id) FROM ref.locality WHERE is_active),'[]'::jsonb))::text
            """,c);
        return Results.Ok(JsonSerializer.Deserialize<JsonElement>((string)(await q.ExecuteScalarAsync(ct))!));
    }

    internal static JsonElement Body(IResult result)
    {
        if (result is IStatusCodeHttpResult status && status.StatusCode is >= 400)
            throw new InvalidOperationException("A marketplace discovery source is unavailable.");
        if (result is not IValueHttpResult value || value.Value is null)
            throw new InvalidOperationException("A marketplace returned an invalid discovery response.");
        return JsonSerializer.SerializeToElement(value.Value,Json);
    }

    private static string Text(JsonElement row,string key,string fallback="") =>
        row.TryGetProperty(key,out var value) && value.ValueKind is not (JsonValueKind.Null or JsonValueKind.Undefined)
            ? value.ToString() : fallback;
    private static decimal? Number(JsonElement row,string key) =>
        row.TryGetProperty(key,out var value) && value.TryGetDecimalSafe(out var number) ? number : null;

    internal static Card Map(string mode,JsonElement row)
    {
        var id=Text(row,"id");
        if(!Guid.TryParse(id,out _))throw new InvalidOperationException("A public record has an invalid identity.");
        var created=Text(row,"publishedAt",Text(row,"createdAt"));
        if(!DateTimeOffset.TryParse(created,CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal,out var date))
            throw new InvalidOperationException("A public record has no valid publication date.");
        var status=mode switch {
            "new-products" => Number(row,"quantity")>0?"available":"out_of_stock",
            "reuse" => Text(row,"availability"),
            "tasks" => Text(row,"status"), _=>Text(row,"status") };
        var seller=mode=="tasks"?Text(row,"owner"):mode=="new-products"?Text(row,"seller"):Text(row,"sellerName");
        var skills=row.TryGetProperty("skills",out var names)&&names.ValueKind==JsonValueKind.Array
            ?string.Join(", ",names.EnumerateArray().Select(x=>Text(x,"name"))):"";
        return new(id,mode,Text(row,"title"),Text(row,"description"),Text(row,mode=="donations"?"categoryName":"category"),
            Text(row,"locality"),date,status,mode,$"/{(mode=="donations"?"donations/needs":mode)}/{id}",
            Text(row,"imageUrl") is {Length:>0} image?image:null,
            mode=="new-products"?Number(row,"price"):mode=="reuse"?Number(row,"askingPrice"):null,
            seller.Length>0?seller:null,mode=="new-products"?$"/stores/{Text(row,"storeId")}":Text(row,"sellerUserId").Length>0?$"/users/{Text(row,"sellerUserId")}":null,
            mode is "new-products" or "reuse"?Number(row,"quantity"):mode=="donations"?Number(row,"remaining"):null,
            mode=="reuse"?Text(row,"condition"):null,Number(row,"budget"),skills,Text(row,"arrangement"),
            mode=="donations"?Text(row,"organizationName"):null,Text(row,"unit"),Number(row,"received"),
            mode=="donations"?Number(row,"quantity"):null,Text(row,"urgency")=="urgent"?3:1,
            Number(row,"ratingCount") is decimal count?(long)count:null,Number(row,"ratingAverage"),
            Text(row,"sellerPhotoUrl") is {Length:>0} photo?photo:Text(row,"storeId") is {Length:>0} store?$"/api/stores/{store}/logo":null,
            row.TryGetProperty("hasVariants",out var variants)&&variants.ValueKind==JsonValueKind.True,Number(row,"variantPriceFrom"),
            mode=="tasks"&&seller.Length>0?seller:null,mode=="tasks"?Text(row,"deadline"):null);
    }

    private static async Task<IResult> Search(HttpRequest request,ConflumixDatabase db,
        IHttpClientFactory clients,IConfiguration config,CancellationToken ct)
    {
        var q=request.Query;
        string Value(string key)=>q[key].ToString().Trim();
        var allowed=new HashSet<string>{"q","mode","category","locality","locationId","status","condition","kind","sort","min","max","page","pageSize"};
        var mode=Value("mode");var sort=Value("sort");
        if(q.Any(x=>!allowed.Contains(x.Key)||x.Value.Count!=1)||q.Any(x=>x.Value.ToString().Length>120)||
            mode is not ("" or "all")&&!Modes.Contains(mode)||
            sort is not ("" or "recommended" or "newest" or "alphabetical" or "price-low" or "price-high" or "urgency" or "distance")||
            Value("kind") is not ("" or "need"))return Results.BadRequest(new{error="Invalid discovery filters. Resource offers are available in HAVEN resource discovery."});
        int page=1,size=24;
        if(q.ContainsKey("page")&&(!int.TryParse(Value("page"),out page)||page<1||page>10000)||
            q.ContainsKey("pageSize")&&(!int.TryParse(Value("pageSize"),out size)||size<1||size>48))return Results.BadRequest();
        decimal? min=null,max=null;
        if(q.ContainsKey("min")){if(!decimal.TryParse(Value("min"),NumberStyles.Number,CultureInfo.InvariantCulture,out var n)||n<0)return Results.BadRequest();min=n;}
        if(q.ContainsKey("max")){if(!decimal.TryParse(Value("max"),NumberStyles.Number,CultureInfo.InvariantCulture,out var n)||n<0)return Results.BadRequest();max=n;}
        if(min>max)return Results.BadRequest();
        if(q.ContainsKey("locationId")){
            if(db.DataSource is null)return Results.Problem(statusCode:503,title:"Location service unavailable");
            await using var geoConnection=await db.DataSource.OpenObservedConnectionAsync(ct);
            await using var geoCommand=new NpgsqlCommand("SELECT 1",geoConnection);
            if(!GeographicScope.Bind(q,geoCommand))return Results.BadRequest(new{error="Invalid location identifier."});
            if(!await GeographicScope.Valid(geoCommand,ct))return Results.NotFound(new{error="Unknown or retired location."});
        }
        if(sort=="distance"&&!q.ContainsKey("locationId"))return Results.BadRequest(new{error="Choose a city, town or village before ordering by approximate distance."});
        request.HttpContext.Response.Headers.CacheControl="no-store";
        try
        {
            var all=new List<Card>();
            foreach(var source in Modes.Where(x=>mode is "" or "all"||x==mode))
            {
                long? expected=null;var read=0;var seen=new HashSet<string>(StringComparer.Ordinal);
                for(var p=1;p<=42;p++)
                {
                    var context=new DefaultHttpContext{RequestServices=request.HttpContext.RequestServices};
                    var query=new Dictionary<string,string?>{{"page",p.ToString()},{"pageSize","24"}};
                    if(Value("q").Length>0)query[source=="donations"?"search":"q"]=Value("q");
                    if(Value("locationId").Length>0)query["locationId"]=Value("locationId");
                    if(source=="tasks")query["status"]="open";
                    context.Request.QueryString=QueryString.Create(query);
                    IResult result=source switch {
                        "new-products"=>await TroveDiscoveryEndpoints.Search(context.Request,db,ct),
                        "reuse"=>await ReuseDiscoveryEndpoints.Search(context.Request,db,clients,config,ct),
                        "tasks"=>await TaskDiscoveryEndpoints.Browse(context.Request,new ClaimsPrincipal(),db,ct),
                        _=>await HavenNeedEndpoints.Browse(context.Request,Value("q"),null,null,null,null,p,db,ct)};
                    var body=Body(result);var count=body.GetProperty("total").GetInt64();
                    if(expected.HasValue&&expected.Value!=count)throw new InvalidOperationException("Discovery changed while loading. Retry the search.");
                    expected=count;
                    if(expected>1000)throw new InvalidOperationException("Narrow your keyword search: a marketplace exceeds the supported 1000-record discovery window.");
                    var rows=body.GetProperty("items").EnumerateArray().ToArray();
                    foreach(var row in rows)if(!seen.Add(Text(row,"id")))throw new InvalidOperationException("Discovery changed while loading. Retry the search.");
                    all.AddRange(rows.Select(x=>Map(source,x)));read+=rows.Length;
                    if(read>=expected)break;
                    if(rows.Length==0||p==42)throw new InvalidOperationException("Discovery changed while loading. Retry the search.");
                }
            }
            if(sort=="distance"){
                await using var distanceConnection=await db.DataSource!.OpenObservedConnectionAsync(ct);
                var points=await GeographicDistance.Orderable(distanceConnection,Guid.Parse(Value("locationId")),all,ct);
                if(points is null)return Results.BadRequest(new{error="Choose a city, town or village with published coordinates for approximate straight-line ordering. Broad administrative scopes still support normal filtering."});
                all=points.ToList();
            }
            var categories=all.Select(x=>x.Category).Where(x=>x.Length>0).Distinct().Order(StringComparer.OrdinalIgnoreCase).ToArray();
            var localities=all.Select(x=>x.Locality).Where(x=>x.Length>0).Distinct().Order(StringComparer.OrdinalIgnoreCase).ToArray();
            var rowsFiltered=all.Where(x=>(Value("category")==""||x.Category==Value("category"))&&
                (Value("locality")==""||string.Equals(x.Locality,Value("locality"),StringComparison.OrdinalIgnoreCase)||string.Equals(x.Locality.ToLowerInvariant().Replace(' ','-'),Value("locality"),StringComparison.OrdinalIgnoreCase))&&
                (Value("condition")==""||x.Condition==Value("condition"))&&
                (Value("status")==""||x.Status==Value("status")||Value("status")=="open"&&x.Mode=="tasks"&&x.Status is "published" or "receiving_proposals")&&
                (Value("kind")==""||x.Mode=="donations")&&
                (!min.HasValue||(x.Price??x.Budget)>=min)&&(!max.HasValue||(x.Price??x.Budget)<=max));
            var sorted=sort switch {
                "distance"=>rowsFiltered.OrderBy(x=>x.DistanceKm??double.PositiveInfinity),
                "alphabetical"=>rowsFiltered.OrderBy(x=>x.Title,StringComparer.OrdinalIgnoreCase),
                "price-low"=>rowsFiltered.OrderBy(x=>x.Price??x.Budget??decimal.MaxValue),
                "price-high"=>rowsFiltered.OrderByDescending(x=>x.Price??x.Budget??decimal.MinValue),
                "urgency"=>rowsFiltered.OrderByDescending(x=>x.Mode=="donations"?x.Urgency:0),
                _=>rowsFiltered.OrderByDescending(x=>x.CreatedAt)};
            var ordered=sorted.ThenBy(x=>x.Mode,StringComparer.Ordinal).ThenBy(x=>x.Id,StringComparer.Ordinal).ToArray();
            return Results.Ok(new{items=ordered.Skip((page-1)*size).Take(size),total=ordered.Length,categories,localities,page,pageSize=size,
                distanceDefinition=sort=="distance"?"Approximate straight-line distance between recorded settlement points, not travel or address distance. Broad, missing and remote locations are unranked.":null,
                scope="Public TROVE products, RELAY listings, open FORGE tasks and HAVEN needs. Resource offers use HAVEN resource discovery."});
        }
        catch(InvalidOperationException error){return Results.Problem(statusCode:503,title:"Unified discovery unavailable",detail:error.Message);}
    }
    private static bool TryGetDecimalSafe(this JsonElement value,out decimal number){number=0;return value.ValueKind==JsonValueKind.Number&&value.TryGetDecimal(out number);}
}
