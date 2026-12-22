using System.Security.Claims;
using System.Text.Json;
using Npgsql;
namespace Conflumix.Api;

public static partial class HavenNeedEndpoints
{
    // Reuses the actual owner reader, then the existing Python need_summary calculation.
    // Other organization dashboard metrics keep their established all-record scope.
    private static async Task<IResult> ScopedSummary(ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,HttpContext context,IConfiguration config,IHttpClientFactory clients,CancellationToken ct)
    {
        var result=await ListOwned(user,profiles,db,context,ct);
        if(result is IStatusCodeHttpResult status&&status.StatusCode is >=400)return result;
        var items=UnifiedDiscoveryEndpoints.Body(result).GetProperty("items");
        var needs=items.EnumerateArray().Select(n=>new{
            id=n.GetProperty("id"),categoryName=n.GetProperty("categoryName"),unit=n.GetProperty("unit"),required=n.GetProperty("quantity"),fulfilled=n.GetProperty("received"),status=n.GetProperty("status"),urgency=n.GetProperty("urgency"),
            locality=n.GetProperty("locality"),localityId=n.GetProperty("localityId"),locationId=n.GetProperty("locationId"),locationContext=n.GetProperty("locationContext"),publishedAt=n.GetProperty("publishedAt")
        }).ToArray();
        if(!Uri.TryCreate(config["Analytics:BaseUrl"],UriKind.Absolute,out var uri)||uri.Scheme is not("http" or "https"))return Results.Problem(statusCode:503,title:"Need analytics unavailable");
        using var client=clients.CreateClient(ProductionDeployment.AnalyticsClient);client.Timeout=TimeSpan.FromSeconds(15);
        try{using var response=await client.PostAsJsonAsync(new Uri(uri,"/v1/haven/need-summary"),new{needs},ct);
            if(!response.IsSuccessStatusCode)return Results.Problem(statusCode:503,title:"Need analytics unavailable");
            return Results.Ok(await response.Content.ReadFromJsonAsync<JsonElement>(ct));
        }catch(Exception error)when(error is HttpRequestException or JsonException||error is TaskCanceledException&&!ct.IsCancellationRequested){return Results.Problem(statusCode:503,title:"Need analytics unavailable",detail:"The analytical service failed. This is not zero activity.");}
    }
}
