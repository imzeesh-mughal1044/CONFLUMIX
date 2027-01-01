using System.Security.Claims;
using System.Text.Json;
using Npgsql;
using NpgsqlTypes;

namespace Conflumix.Api;

/// <summary>Natural-grain, participant-scoped HAVEN snapshots; no business mutations.</summary>
public static class HavenIntelligenceEndpoints
{
    private static readonly SemaphoreSlim Readers = new(2, 2);
    public static bool ValidRole(string role) => role is "organization" or "resource";
    public static bool ValidStatus(string status) => status is "all" or "draft" or "published" or "approved" or "matched" or "allocated" or "fulfilled" or "closed" or "rejected" or "paused" or "cancelled" or "proposed";
    public static void MapHavenIntelligenceEndpoints(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/haven/intelligence", Get).RequireAuthorization().RequireRateLimiting("seller");
    private static IResult Unavailable() => Results.Problem(statusCode:503,title:"HAVEN intelligence unavailable",detail:"Retry shortly. Unavailable sources do not mean zero activity.");

    private static async Task<IResult> Get(HttpContext http, ClaimsPrincipal user, ProfileStore profiles,
        ConflumixDatabase database, IConfiguration config, IHttpClientFactory clients, CancellationToken ct)
    {
        http.Response.Headers.CacheControl="private, no-store";
        var q=http.Request.Query;
        var allowed=new HashSet<string>{"role","from","to","frequency","entityId","category","status","locationId","unit","mechanism"};
        if(q.Any(x=>!allowed.Contains(x.Key)||x.Value.Count!=1||x.Value.ToString().Length>160))return Results.BadRequest();
        var role=q["role"].ToString();var status=q["status"].ToString();if(status=="")status="all";
        var frequency=q["frequency"].ToString();if(frequency=="")frequency="daily";
        var mechanism=q["mechanism"].ToString();
        if(!ValidRole(role)||!ValidStatus(status)||frequency is not("daily" or "weekly" or "monthly")||mechanism is not("" or "physical_donation" or "direct_money" or "trove_seller" or "reuse_seller" or "forge_publisher" or "forge_solver" or "sponsored_purchase"))return Results.BadRequest();
        var today=DateOnly.FromDateTime(DateTime.UtcNow.AddHours(5));var from=today.AddDays(-29);var to=today;
        if(q.ContainsKey("from")&&!DateOnly.TryParseExact(q["from"],"yyyy-MM-dd",out from)||q.ContainsKey("to")&&!DateOnly.TryParseExact(q["to"],"yyyy-MM-dd",out to)||from>to||to>today||to.DayNumber-from.DayNumber>365)return Results.BadRequest();
        var ids=new Dictionary<string,Guid?>();
        foreach(var name in new[]{"entityId","category","locationId"}){ids[name]=null;if(q.ContainsKey(name)){if(!Guid.TryParse(q[name],out var id))return Results.BadRequest();ids[name]=id;}}
        if(!await Readers.WaitAsync(0,ct)){http.Response.Headers.RetryAfter="2";return Unavailable();}
        Dictionary<string,object> payload;
        var start=new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue),TimeSpan.FromHours(5)).ToUniversalTime();
        var end=new DateTimeOffset(to.AddDays(1).ToDateTime(TimeOnly.MinValue),TimeSpan.FromHours(5)).ToUniversalTime();
        try
        {
            var actor=await profiles.EnsureAsync(user,ct);if(actor is null)return Results.Unauthorized();if(actor.Status!="active")return Results.Forbid();
            if(database.DataSource is null)return Unavailable();
            await using var c=await database.DataSource.OpenObservedConnectionAsync(ct);
            await using var tx=await c.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead,ct);
            await using(var ro=new NpgsqlCommand("SET TRANSACTION READ ONLY",c,tx))await ro.ExecuteNonQueryAsync(ct);
            await HavenOrganizationEndpoints.Actor(c,tx,actor.AccountId,ct);
            await using(var context=new NpgsqlCommand("SELECT set_config('app.haven_public','on',true)",c,tx))await context.ExecuteScalarAsync(ct);
            async Task<List<JsonElement>> Rows(string sql,int cap=10000)
            {
                await using var command=new NpgsqlCommand(sql,c,tx);
                command.Parameters.AddWithValue("actor",actor.AccountId);
                foreach(var name in ids.Keys)command.Parameters.Add(name,NpgsqlDbType.Uuid).Value=(object?)ids[name]??DBNull.Value;
                command.Parameters.AddWithValue("status",status);command.Parameters.AddWithValue("unit",q["unit"].ToString());
                command.Parameters.AddWithValue("previous",start-(end-start));command.Parameters.AddWithValue("end",end);
                var rows=new List<JsonElement>();await using var reader=await command.ExecuteReaderAsync(ct);
                while(await reader.ReadAsync(ct)){if(rows.Count==cap)throw new InvalidDataException("Source limit exceeded");rows.Add(JsonSerializer.Deserialize<JsonElement>(reader.GetString(0)));}
                return rows;
            }
            // Read predicate mirrors current Studio eligibility without acquiring a write lock.
            if(role=="organization"){
                var organization=await Rows("""
                    SELECT to_jsonb(o.id)::text FROM app.haven_organization_profile p JOIN app.organization o ON o.id=p.organization_id
                    JOIN app.organization_member m ON m.organization_id=o.id AND m.user_id=@actor AND m.role='owner' AND m.status='active'
                    WHERE p.owner_user_id=@actor AND o.created_by=@actor AND p.completed_at IS NOT NULL AND o.verification_status NOT IN ('suspended','rejected')
                    """);
                if(organization.Count!=1)return Results.Problem(statusCode:409,title:"Complete your active organization profile first.");
            }
            var scope=role=="organization"?"n.requester_user_id=@actor AND EXISTS(SELECT 1 FROM app.haven_organization_profile p WHERE p.organization_id=n.organization_id AND p.owner_user_id=@actor)":"r.donor_user_id=@actor";
            var entities=await Rows(role=="organization"?$"""
                SELECT jsonb_build_object('id',n.id,'title',n.title,'categoryId',n.category_id,'category',cat.name,'unit',n.unit,'status',n.status,
                  'publishedAt',n.published_at,'createdAt',n.created_at,'requested',n.quantity_required,'received',n.quantity_fulfilled,
                  'allocated',n.quantity_fulfilled+app.haven_reserved_need_quantity(n.id),'priority',n.urgency,'specifications',n.marketplace_requirements,
                  'locationId',n.location_id,'location',geo.name)::text
                FROM app.donation_need n JOIN ref.category cat ON cat.id=n.category_id LEFT JOIN ref.geo_location geo ON geo.id=n.location_id
                WHERE {scope} ORDER BY n.id LIMIT 2001
                """:$"""
                SELECT jsonb_build_object('id',r.id,'title',r.title,'categoryId',r.category_id,'category',cat.name,'unit',r.unit,'status',r.status,
                  'publishedAt',r.published_at,'createdAt',r.created_at,'available',r.available_quantity,'locationId',r.location_id,'location',geo.name)::text
                FROM app.donation_resource r JOIN ref.category cat ON cat.id=r.category_id LEFT JOIN ref.geo_location geo ON geo.id=r.location_id
                WHERE {scope} ORDER BY r.id LIMIT 2001
                """,2000);
            if(ids["entityId"].HasValue&&!entities.Any(e=>e.GetProperty("id").GetGuid()==ids["entityId"]))return Results.NotFound();
            var observations=await Rows($"""
                SELECT (value || CASE WHEN value->>'kind'='contribution' AND value->>'source'='reuse' THEN
                  jsonb_build_object('source',CASE WHEN EXISTS(SELECT 1 FROM app.donation_claim claim JOIN app.reuse_listing listing ON listing.id=claim.reuse_listing_id
                    WHERE claim.id=(value->>'id')::uuid AND listing.owner_user_id IS NOT NULL) THEN 'community' ELSE 'professional' END)
                  WHEN value->>'kind'='sponsorship' AND value->>'source'='reuse' THEN jsonb_build_object('source','professional') ELSE jsonb_build_object() END)::text
                FROM app.haven_impact_observations('{(role=="organization"?"organization":"donor")}') value
                """,10000);
            var matches=role=="organization"?await Rows("""
                SELECT jsonb_build_object('id',m.id,'entityId',m.need_id,'pool',coalesce(r.item_id,r.id),'quantity',r.available_quantity,'unit',r.unit,
                  'needUnit',n.unit,'source','haven','evaluatedAt',m.evaluated_at,'eligible',m.category_compatibility='compatible' AND m.locality_compatibility='compatible'
                   AND m.handover_compatibility='compatible' AND m.quantity_coverage IN ('full','partial'))::text
                FROM app.donation_match m JOIN app.donation_need n ON n.id=m.need_id JOIN app.donation_resource r ON r.id=m.resource_id
                JOIN app.app_user donor ON donor.id=r.donor_user_id AND donor.status='active'
                WHERE n.requester_user_id=@actor AND m.is_active AND n.status IN ('published','approved','matched','allocated')
                  AND r.status='active' AND r.published_at IS NOT NULL AND r.availability IN ('available','limited') AND r.available_quantity>0
                  AND r.donor_user_id<>@actor AND (r.donor_organization_id IS NULL OR app.haven_public_organization_eligible(r.donor_organization_id))
                ORDER BY m.id LIMIT 10001
                """):[];
            var commercial=role=="organization"?await Rows("""
                SELECT jsonb_build_object('id',o.id,'entityId',o.need_id,'pool',coalesce(o.evidence->>'itemId',o.mode||':'||coalesce(o.product_listing_id,o.reuse_listing_id)::text),
                  'source',CASE WHEN o.mode='trove' THEN 'trove' WHEN l.owner_user_id IS NOT NULL THEN 'community' ELSE 'professional' END,
                  'quantity',o.available_quantity,'consented',o.sponsorship_enabled AND o.sponsorship_fingerprint=o.fingerprint,'consentedQuantity',o.sponsorship_quantity,
                  'score',o.score,'eligible',o.eligibility='eligible' AND o.decision<>'declined','evaluatedAt',o.evaluated_at)::text
                FROM app.haven_listing_opportunity o JOIN app.donation_need n ON n.id=o.need_id LEFT JOIN app.reuse_listing l ON l.id=o.reuse_listing_id
                WHERE n.requester_user_id=@actor AND o.active AND n.status IN ('published','approved','matched','allocated') ORDER BY o.id LIMIT 10001
                """):[];
            var entityTable=role=="organization"?"app.donation_need":"app.donation_resource";
            var ownerColumn=role=="organization"?"requester_user_id":"donor_user_id";
            var entityType=role=="organization"?"need":"resource";
            var events=await Rows($"""
                SELECT jsonb_build_object('id',e.id,'entityId',e.entity_id,'type',e.event_type,'occurredAt',e.occurred_at,'visitor',e.visitor_key,'source',e.source,'impressionId',e.impression_id)::text
                FROM app.marketplace_engagement_event e JOIN {entityTable} x ON x.id=e.entity_id WHERE e.entity_type='{entityType}' AND x.{ownerColumn}=@actor
                  AND e.occurred_at>=@previous AND e.occurred_at<@end ORDER BY e.occurred_at,e.id LIMIT 20001
                """,20000);
            var collection=await Rows("SELECT jsonb_build_object('startedAt',started_at)::text FROM app.marketplace_engagement_collection WHERE singleton",1);
            var matchingState=await Rows("SELECT jsonb_build_object('at',completed_at)::text FROM app.haven_matching_state",1);
            if(collection.Count!=1)return Unavailable();
            payload=new(){["role"]=role,["start"]=start,["end"]=end,["observedThrough"]=DateTimeOffset.UtcNow,["frequency"]=frequency,
                ["entities"]=entities,["events"]=events,["observations"]=observations,["matches"]=matches,["commercial"]=commercial,["collectionStartedAt"]=collection[0].GetProperty("startedAt"),["matchingEvaluatedAt"]=matchingState.Count==1?matchingState[0].GetProperty("at"):(object?)null!,
                ["filters"]=new{entityId=q["entityId"].ToString(),category=q["category"].ToString(),status,locationId=q["locationId"].ToString(),unit=q["unit"].ToString(),mechanism}};
            await tx.CommitAsync(ct);
        }
        catch(Exception ex)when(ex is NpgsqlException or InvalidDataException){http.Response.Headers.RetryAfter="2";return Unavailable();}
        finally{Readers.Release();}
        // All connections and the source-reader permit are released before network I/O.
        try{
            if(!Uri.TryCreate(config["Analytics:BaseUrl"],UriKind.Absolute,out var uri))return Unavailable();
            using var client=clients.CreateClient(ProductionDeployment.AnalyticsClient);client.Timeout=TimeSpan.FromSeconds(20);
            using var response=await client.PostAsJsonAsync(new Uri(uri,"/v1/haven/resource-social-intelligence"),payload,ct);
            return response.IsSuccessStatusCode?Results.Ok(await response.Content.ReadFromJsonAsync<JsonElement>(ct)):Unavailable();
        }catch(Exception ex)when(ex is HttpRequestException or JsonException||ex is TaskCanceledException&&!ct.IsCancellationRequested){return Unavailable();}
    }
}
