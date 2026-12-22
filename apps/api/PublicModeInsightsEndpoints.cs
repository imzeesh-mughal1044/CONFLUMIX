using System.Globalization;
using System.Text.Json;

namespace Conflumix.Api;

/// <summary>Aggregate existing public readers only; no new SQL visibility or private matching access.</summary>
public static class PublicModeInsightsEndpoints
{
    public static void MapPublicModeInsightsEndpoints(this IEndpointRouteBuilder app)=>
        app.MapGet("/api/insights/{mode}",Read).RequireRateLimiting("seller");

    public static bool Valid(string mode,IQueryCollection query)
    {
        var allowed=mode=="reuse"?new[]{"range","start","end","category","condition","status","minPrice","maxPrice"}:new[]{"range","start","end","category","locality","urgency","recordType"};
        allowed=allowed.Concat(new[]{"locationId"}).ToArray();
        if(query.TryGetValue("locationId",out var geographic)&&!Guid.TryParse(geographic,out _))return false;
        if(mode is not ("reuse" or "donations")||query.Any(x=>!allowed.Contains(x.Key)||x.Value.Count!=1||x.Value.ToString().Length>120))return false;
        var range=query["range"].ToString();
        if(range is not ("" or "7" or "30" or "90" or "year" or "custom"))return false;
        if(range=="custom"&&(!DateOnly.TryParseExact(query["start"],"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var from)||!DateOnly.TryParseExact(query["end"],"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var to)||from>to))return false;
        decimal? min=null,max=null;
        foreach(var key in new[]{"minPrice","maxPrice"})if(query[key].ToString() is {Length:>0} value){if(!decimal.TryParse(value,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var n)||n<0||n>1000000000000m)return false;if(key=="minPrice")min=n;else max=n;}
        return !(min>max)&&query["recordType"].ToString() is "" or "all" or "resources" or "needs"&&query["urgency"].ToString() is "" or "priority" or "standard" or "none";
    }
    private static string Text(JsonElement row,string key,string fallback="")=>row.TryGetProperty(key,out var v)&&v.ValueKind!=JsonValueKind.Null?v.ToString():fallback;
    private static async Task<IResult> Read(string mode,HttpRequest request,ConflumixDatabase db,IHttpClientFactory clients,IConfiguration config,CancellationToken ct)
    {
        if(!Valid(mode,request.Query))return Results.BadRequest(new{error="Invalid public Insights filters."});
        request.HttpContext.Response.Headers.CacheControl="no-store";
        if(!Uri.TryCreate(config["Analytics:BaseUrl"],UriKind.Absolute,out var uri)||uri.Scheme is not ("http" or "https"))return Unavailable();
        var records=new List<object>();
        try{
            foreach(var source in mode=="reuse"?new[]{"reuse"}:new[]{"resource","need"}){
                long? expected=null;var seen=new HashSet<string>();
                for(var page=1;page<=42;page++){
                    var context=new DefaultHttpContext{RequestServices=request.HttpContext.RequestServices};
                    context.Request.QueryString=QueryString.Create(new Dictionary<string,string?>{{"page",page.ToString()},{"pageSize","24"},{"sort","newest"},{"locationId",request.Query["locationId"]}}.Where(pair=>!string.IsNullOrEmpty(pair.Value)));
                    var response=source switch{
                        "reuse"=>await ReuseDiscoveryEndpoints.Search(context.Request,db,clients,config,ct),
                        "resource"=>await HavenResourceEndpoints.Browse(context.Request,db,ct),
                        _=>await HavenNeedEndpoints.Browse(context.Request,null,null,null,null,null,page,db,ct)};
                    var body=UnifiedDiscoveryEndpoints.Body(response);var total=body.GetProperty("total").GetInt64();
                    if(total>1000||expected.HasValue&&expected!=total)throw new InvalidOperationException("Public source exceeds its supported window or changed while loading.");
                    expected=total;
                    var rows=body.GetProperty("items").EnumerateArray().ToArray();
                    foreach(var row in rows){
                        var id=Text(row,"id");if(!seen.Add(id))throw new InvalidOperationException("Public source changed while loading.");
                        records.Add(new{id,kind=source,category=Text(row,source=="reuse"?"category":"categoryId"),categoryName=Text(row,source=="reuse"?"category":"categoryName"),
                            locality=Text(row,"locality"),locationId=Text(row,"locationId"),localityId=Text(row,"localityId"),locationContext=Text(row,"locationContext"),createdAt=Text(row,"createdAt"),status=Text(row,"status",source=="reuse"?"active":""),
                            availability=Text(row,"availability"),condition=Text(row,"condition"),classification=Text(row,"classification"),
                            price=row.TryGetProperty("askingPrice",out var price)?(decimal?)price.GetDecimal():null,urgency=Text(row,"urgency","none")});
                    }
                    if(seen.Count==total)break;
                    if(rows.Length==0||page==42)throw new InvalidOperationException("Incomplete public source.");
                }
            }
            using var http=clients.CreateClient(ProductionDeployment.AnalyticsClient);http.Timeout=TimeSpan.FromSeconds(15);
            using var result=await http.PostAsJsonAsync(new Uri(uri,"/v1/public/mode-insights"),new{mode,records,filters=request.Query.ToDictionary(x=>x.Key,x=>x.Value.ToString()),asOf=DateTimeOffset.UtcNow},ct);
            return result.IsSuccessStatusCode?Results.Ok(await result.Content.ReadFromJsonAsync<JsonElement>(ct)):Unavailable();
        }
        catch(Exception e)when(e is InvalidOperationException or HttpRequestException or JsonException||e is TaskCanceledException&&!ct.IsCancellationRequested){return Unavailable();}
    }
    private static IResult Unavailable()=>Results.Problem(statusCode:503,title:"Public Insights unavailable",detail:"A source or analytics service could not complete the request. This is not zero activity; retry later.");
}
