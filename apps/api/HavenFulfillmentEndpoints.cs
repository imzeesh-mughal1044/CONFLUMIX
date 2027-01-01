using System.Security.Claims;
using System.Text.Json;
using Npgsql;
using NpgsqlTypes;

namespace Conflumix.Api;

public static partial class HavenContributionEndpoints
{
    public static void MapHavenFulfillmentEndpoints(this IEndpointRouteBuilder app)
    {
        var routes=app.MapGroup("/api/haven/fulfillment/{workspace}").RequireAuthorization().RequireRateLimiting("seller");
        routes.MapGet("/handovers",ReadHandovers);
        routes.MapPost("/handovers/{id:guid}/{operation}",ChangeHandover)
            .WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(16384));
        routes.MapGet("/analytics",ReadImpact);
        app.MapGet("/api/haven/impact",ReadPublicImpact).RequireRateLimiting("forge");
    }
    static bool PhysicalWorkspace(string workspace)=>workspace is "organization" or "trove" or "reuse" or "community" or "donor";
    static async Task<bool> FulfillmentReady(NpgsqlConnection c,CancellationToken ct)
    {await using var q=new NpgsqlCommand("SELECT to_regprocedure('app.haven_handover_action(text,uuid,text,jsonb)') IS NOT NULL",c);return await q.ExecuteScalarAsync(ct) is true;}
    static IResult FulfillmentUnavailable()=>Results.Problem(statusCode:503,title:"HAVEN fulfillment unavailable",detail:"The approved receipt migration or a required service is unavailable. No receipt was recorded.");
    static async Task<IResult> ReadPublicImpact(ConflumixDatabase db,HttpContext http,CancellationToken ct)
    {
        if(db.DataSource is null)return FulfillmentUnavailable();http.Response.Headers.CacheControl="no-store";
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);if(!await FulfillmentReady(c,ct))return FulfillmentUnavailable();
        await using var q=new NpgsqlCommand("SELECT app.haven_public_impact()::text",c);
        return Results.Ok(JsonSerializer.Deserialize<JsonElement>((string)(await q.ExecuteScalarAsync(ct))!));
    }
    static async Task<IResult> ReadHandovers(string workspace,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,HttpContext http,CancellationToken ct)
    {
        if(!PhysicalWorkspace(workspace))return Results.BadRequest(new{error="Select a physical contributor workspace."});
        var actor=await ContributionActor(user,profiles,ct);if(actor is null)return Results.Unauthorized();
        if(db.DataSource is null)return FulfillmentUnavailable();http.Response.Headers.CacheControl="private,no-store";
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);if(!await FulfillmentReady(c,ct))return FulfillmentUnavailable();
        await using var tx=await c.BeginTransactionAsync(ct);await Context(c,tx,actor.AccountId,ct);
        var items=new List<JsonElement>();
        await using(var q=new NpgsqlCommand("SELECT value::text FROM app.haven_handover_records(@scope) value",c,tx)){
            q.Parameters.AddWithValue("scope",workspace);await using var r=await q.ExecuteReaderAsync(ct);
            while(await r.ReadAsync(ct))items.Add(JsonSerializer.Deserialize<JsonElement>(r.GetString(0)));
        }
        if(items.Count>1000)return Results.Problem(statusCode:503,title:"Handover cohort exceeds supported limit");
        return Results.Ok(new{actorId=actor.AccountId,items});
    }
    static async Task<IResult> ChangeHandover(string workspace,Guid id,string operation,JsonElement input,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,HttpContext http,CancellationToken ct)
    {
        if(!PhysicalWorkspace(workspace)||operation is not("start" or "propose" or "confirm" or "ready" or "dispatch" or "receive" or "issue" or "resolve" or "cancel")||input.ValueKind!=JsonValueKind.Object)return Results.BadRequest();
        var actor=await ContributionActor(user,profiles,ct);if(actor is null)return Results.Unauthorized();if(db.DataSource is null)return FulfillmentUnavailable();
        http.Response.Headers.CacheControl="private,no-store";await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);if(!await FulfillmentReady(c,ct))return FulfillmentUnavailable();
        await using var tx=await c.BeginTransactionAsync(ct);await Context(c,tx,actor.AccountId,ct);
        try{
            await using var q=new NpgsqlCommand("SELECT app.haven_handover_action(@scope,@id,@operation,@input)::text",c,tx);
            q.Parameters.AddWithValue("scope",workspace);q.Parameters.AddWithValue("id",id);q.Parameters.AddWithValue("operation",operation);q.Parameters.AddWithValue("input",NpgsqlDbType.Jsonb,input.GetRawText());
            var result=JsonSerializer.Deserialize<JsonElement>((string)(await q.ExecuteScalarAsync(ct))!);await tx.CommitAsync(ct);return Results.Ok(result);
        }catch(PostgresException ex)when(ex.SqlState is "23514" or "23505" or "40001" or "40P01"){return Results.Conflict(new{error="The handover changed or this action is not eligible. Reload and review quantities, arrangement and commercial inspection."});}
        catch(PostgresException ex)when(ex.SqlState=="42501"){return Results.NotFound();}
        catch(PostgresException ex)when(ex.SqlState is "22P02" or "22007" or "22008" or "22003" or "23502"){return Results.BadRequest(new{error="Review the handover fields and quantities."});}
    }
    static async Task<IResult> ReadImpact(string workspace,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,IConfiguration config,IHttpClientFactory clients,HttpContext http,CancellationToken ct)
    {
        if(!HavenWorkspaceScope.Valid(workspace))return Results.BadRequest();
        var actor=await ContributionActor(user,profiles,ct);if(actor is null)return Results.Unauthorized();if(db.DataSource is null)return FulfillmentUnavailable();
        http.Response.Headers.CacheControl="private,no-store";await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);if(!await FulfillmentReady(c,ct))return FulfillmentUnavailable();
        var observations=new List<JsonElement>();await using(var tx=await c.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead,ct)){
            await Context(c,tx,actor.AccountId,ct);
            if(ForgeScope(workspace)&&!await ForgeAccess(c,tx,actor.AccountId,workspace,ct))return Results.Forbid();
            await using var q=new NpgsqlCommand("SELECT (value||coalesce((SELECT jsonb_build_object('locationId',n.location_id,'localityId',n.locality_id,'locationContext',(SELECT p.name FROM ref.geo_location g JOIN ref.geo_location p ON p.id=g.admin_parent_id WHERE g.id=n.location_id),'locality',coalesce((SELECT name FROM ref.geo_location WHERE id=n.location_id),value->>'locality')) FROM app.donation_need n WHERE n.id=(value->>'needId')::uuid),'{}'::jsonb))::text FROM app.haven_impact_observations(@scope) value",c,tx);q.Parameters.AddWithValue("scope",workspace);
            await using(var r=await q.ExecuteReaderAsync(ct))while(await r.ReadAsync(ct))observations.Add(JsonSerializer.Deserialize<JsonElement>(r.GetString(0)));
            if(observations.Count>10000)return Results.Problem(statusCode:503,title:"Impact analytics exceeds supported cohort limit");await tx.CommitAsync(ct);
        }
        // The committed snapshot is materialized; Python must not retain a DB slot.
        await c.CloseAsync();
        var filters=http.Request.Query.Where(p=>p.Key is "from" or "to" or "needId" or "source" or "category" or "mechanism" or "fulfillment" or "payment").ToDictionary(p=>p.Key,p=>p.Value.ToString());
        if(filters.Values.Any(v=>v.Length>100))return Results.BadRequest();
        if(!Uri.TryCreate(config["Analytics:BaseUrl"],UriKind.Absolute,out var uri))return FulfillmentUnavailable();
        using var client=clients.CreateClient(ProductionDeployment.AnalyticsClient);client.Timeout=TimeSpan.FromSeconds(15);
        try{using var response=await client.PostAsJsonAsync(new Uri(uri,"/v1/haven/impact-analysis"),new{observations,filters,workspace,asOf=DateTimeOffset.UtcNow},ct);
            if(response.StatusCode==System.Net.HttpStatusCode.UnprocessableEntity)return Results.BadRequest(new{error="Review analytical filters."});
            return response.IsSuccessStatusCode?Results.Ok(await response.Content.ReadFromJsonAsync<JsonElement>(ct)):FulfillmentUnavailable();
        }catch(Exception ex)when(ex is HttpRequestException or JsonException||ex is TaskCanceledException&&!ct.IsCancellationRequested){return FulfillmentUnavailable();}
    }
}
