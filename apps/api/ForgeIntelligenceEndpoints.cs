using System.Security.Claims;
using System.Text.Json;
using Npgsql;
using NpgsqlTypes;

namespace Conflumix.Api;

/// <summary>Read-only FORGE snapshots. Participant scope is chosen by the server, never by a user identifier.</summary>
public static class ForgeIntelligenceEndpoints
{
    private static readonly SemaphoreSlim Readers = new(2, 2);
    public static bool ValidRole(string role) => role is "publisher" or "solver";
    public static bool ValidStatus(string status) => status is "all" or "published" or "receiving_proposals" or "under_review" or "solver_selected" or "in_progress" or "submitted" or "revision" or "completed" or "closed" or "expired" or "cancelled" or "disputed";
    public static void MapForgeIntelligenceEndpoints(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/tasks/analytics/intelligence", Get).RequireAuthorization().RequireRateLimiting("forge");

    private static IResult Unavailable(string detail = "Recorded FORGE intelligence is unavailable. Retry without changing any task.") =>
        Results.Problem(statusCode:503, title:"FORGE intelligence unavailable", detail:detail);

    private static async Task<IResult> Get(HttpContext http, ClaimsPrincipal user, ProfileStore profiles,
        ConflumixDatabase database, IConfiguration config, IHttpClientFactory clients, CancellationToken ct)
    {
        http.Response.Headers.CacheControl = "private, no-store";
        var query = http.Request.Query;
        var allowed = new HashSet<string>{"role","from","to","frequency","taskId","category","skill","status","locationId","arrangement","mySkills"};
        if(query.Any(q => !allowed.Contains(q.Key) || q.Value.Count != 1 || q.Value.ToString().Length > 160)) return Results.BadRequest(new{error="Unsupported or duplicate analytical filter."});
        var role = query["role"].ToString();
        var frequency = query["frequency"].ToString(); if(frequency=="")frequency="daily";
        var status = query["status"].ToString(); if(status=="")status="all";
        var arrangement = query["arrangement"].ToString();
        if(!ValidRole(role) || !ValidStatus(status) || frequency is not ("daily" or "weekly" or "monthly") || arrangement is not ("" or "remote" or "local" or "hybrid") || query["mySkills"].ToString() is not ("" or "true" or "false")) return Results.BadRequest();
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(5));
        var from=today.AddDays(-29);var to=today;
        if(query.ContainsKey("from") && !DateOnly.TryParseExact(query["from"],"yyyy-MM-dd",out from) || query.ContainsKey("to") && !DateOnly.TryParseExact(query["to"],"yyyy-MM-dd",out to) || from>to || to>today || to.DayNumber-from.DayNumber>365) return Results.BadRequest(new{error="Choose at most 366 inclusive dates through today, in Pakistan time."});
        Guid? taskId=null,location=null;
        if(query.ContainsKey("taskId")){if(!Guid.TryParse(query["taskId"],out var id))return Results.BadRequest();taskId=id;}
        if(query.ContainsKey("locationId")){if(!Guid.TryParse(query["locationId"],out var id))return Results.BadRequest();location=id;}
        var start=new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue),TimeSpan.FromHours(5)).ToUniversalTime();
        var end=new DateTimeOffset(to.AddDays(1).ToDateTime(TimeOnly.MinValue),TimeSpan.FromHours(5)).ToUniversalTime();
        var publisher=role=="publisher";
        if(publisher && query["mySkills"]=="true" || query.ContainsKey("category") && query["category"]!="" && !Guid.TryParse(query["category"],out _))return Results.BadRequest();
        if(!await Readers.WaitAsync(0,ct)){http.Response.Headers.RetryAfter="2";return Unavailable("Two FORGE snapshot reads are already running. Retry shortly.");}
        Dictionary<string,object> payload;
        try
        {
            var actor=await profiles.EnsureAsync(user,ct);
            if(actor is null)return Results.Unauthorized();
            if(actor.Status!="active")return Results.Forbid();
            if(database.DataSource is null)return Unavailable();
            await using var connection=await database.DataSource.OpenObservedConnectionAsync(ct);
            await using var tx=await connection.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead,ct);
            await using(var ro=new NpgsqlCommand("SET TRANSACTION READ ONLY",connection,tx))await ro.ExecuteNonQueryAsync(ct);
            async Task<List<JsonElement>> Rows(string sql)
            {
                await using var cmd=new NpgsqlCommand(sql,connection,tx);
                cmd.Parameters.AddWithValue("actor",actor.AccountId);cmd.Parameters.AddWithValue("publisher",publisher);
                cmd.Parameters.Add("task",NpgsqlDbType.Uuid).Value=(object?)taskId??DBNull.Value;
                cmd.Parameters.Add("location",NpgsqlDbType.Uuid).Value=(object?)location??DBNull.Value;
                cmd.Parameters.AddWithValue("category",query["category"].ToString());cmd.Parameters.AddWithValue("skill",query["skill"].ToString());
                cmd.Parameters.AddWithValue("status",status);cmd.Parameters.AddWithValue("arrangement",arrangement);
                cmd.Parameters.AddWithValue("previous",start-(end-start));cmd.Parameters.AddWithValue("end",end);
                var rows=new List<JsonElement>();await using var reader=await cmd.ExecuteReaderAsync(ct);
                while(await reader.ReadAsync(ct))rows.Add(JsonSerializer.Deserialize<JsonElement>(reader.GetString(0)));
                return rows;
            }
            if(taskId.HasValue)
            {
                var found=await Rows($"SELECT to_jsonb(t.id)::text FROM app.task t WHERE t.id=@task AND {(publisher?"t.owner_user_id=@actor":$"({TaskDiscoveryEndpoints.PublicWhere} OR EXISTS(SELECT 1 FROM app.task_proposal p WHERE p.task_id=t.id AND p.solver_user_id=@actor))")}");
                if(found.Count==0)return Results.NotFound();
            }
            // The same parameterized predicate narrows all sources before transfer.
            var scope=$"""
                t.published_at IS NOT NULL AND t.published_at<@end
                AND { (publisher ? "t.owner_user_id=@actor" : $"({TaskDiscoveryEndpoints.PublicWhere} OR EXISTS(SELECT 1 FROM app.task_proposal mine WHERE mine.task_id=t.id AND mine.solver_user_id=@actor AND mine.submitted_at IS NOT NULL))") }
                AND (@task IS NULL OR t.id=@task) AND (@category='' OR t.category_id::text=@category)
                AND (@skill='' OR EXISTS(SELECT 1 FROM app.task_required_skill sk WHERE sk.task_id=t.id AND sk.skill_key=@skill))
                AND (@status='all' OR t.status=@status) AND (@location IS NULL OR t.location_id IN(SELECT id FROM ref.geo_descendants(@location)))
                AND (@arrangement='' OR t.arrangement=@arrangement)
                """;
            var tasks=await Rows($"""
                SELECT jsonb_build_object('id',t.id,'title',t.title,'status',t.status,'categoryId',t.category_id,'category',coalesce(c.name,'Uncategorised'),
                  'budget',t.budget_amount,'budgetType',t.budget_type,'currency',t.currency,'arrangement',t.arrangement,'duration',t.duration,
                  'experience',t.experience_level,'scope',t.category_fields,'publishedAt',t.published_at,'deadline',t.deadline,
                  'isOwner',t.owner_user_id=@actor,'isPublic',({TaskDiscoveryEndpoints.PublicWhere}),
                  'locationId',geo.id,'location',geo.name,
                  'skills',coalesce((SELECT jsonb_agg(jsonb_build_object('key',s.skill_key,'label',s.name)) FROM app.task_required_skill s WHERE s.task_id=t.id),'[]'),
                  'proposals',coalesce((SELECT jsonb_agg(x.row) FROM (SELECT jsonb_build_object('id',p.id,'status',p.status,'at',p.submitted_at,'applicant',p.solver_user_id,
                    'amount',CASE WHEN @publisher THEN p.proposed_compensation ELSE NULL END) row FROM app.task_proposal p JOIN app.app_user solver ON solver.id=p.solver_user_id
                    WHERE p.task_id=t.id AND p.status<>'draft' AND p.submitted_at IS NOT NULL AND solver.status='active' AND p.solver_user_id<>t.owner_user_id ORDER BY p.submitted_at,p.id LIMIT 1001)x),'[]'),
                  'assignedAt',a.assigned_at,'firstSubmission',(SELECT min(s.submitted_at) FROM app.task_submission s WHERE s.assignment_id=a.id),
                  'completedAt',CASE WHEN t.status='completed' AND a.status='completed' THEN (SELECT min(completed_at) FROM app.task_completion z WHERE z.assignment_id=a.id AND z.outcome='completed') END)::text
                FROM app.task t LEFT JOIN ref.category c ON c.id=t.category_id LEFT JOIN app.task_assignment a ON a.task_id=t.id
                LEFT JOIN ref.geo_location geo ON geo.id=t.location_id AND geo.status='active' AND geo.type='settlement'
                WHERE {scope} ORDER BY t.published_at,t.id LIMIT 2001
                """);
            if(tasks.Count>2000 || tasks.Any(t=>t.GetProperty("proposals").GetArrayLength()>1000) || tasks.Sum(t=>t.GetProperty("proposals").GetArrayLength())>20000)return Unavailable("Refine the task filters; the complete source exceeds its safe bound.");
            var events=publisher?await Rows($"""
                SELECT jsonb_build_object('id',e.id,'task_id',e.entity_id,'type',e.event_type,'occurredAt',e.occurred_at,'visitor',e.visitor_key,'source',e.source,'impressionId',e.impression_id)::text
                FROM app.marketplace_engagement_event e JOIN app.task t ON t.id=e.entity_id
                WHERE e.entity_type='task' AND {scope} AND e.occurred_at>=@previous AND e.occurred_at<@end ORDER BY e.occurred_at,e.id LIMIT 20001
                """):[];
            var assignments=await Rows($"""
                SELECT jsonb_build_object('id',a.id,'task_id',a.task_id,'status',a.status,'assignedAt',a.assigned_at,'agreed',a.agreed_compensation,'currency',a.currency,
                  'completedAt',(SELECT min(completed_at) FROM app.task_completion z WHERE z.assignment_id=a.id AND z.outcome='completed'),
                  'paymentState',p.state,'paymentCurrency',p.currency,'paymentMinor',p.amount_minor)::text
                FROM app.task_assignment a JOIN app.task t ON t.id=a.task_id LEFT JOIN app.payment p ON p.forge_assignment_id=a.id AND p.mode='forge'
                WHERE {scope} AND { (publisher ? "a.owner_user_id=@actor" : "a.solver_user_id=@actor") } ORDER BY a.assigned_at,a.id LIMIT 10001
                """);
            var personal=publisher?new List<JsonElement>():await Rows($"""
                SELECT jsonb_build_object('id',p.id,'task_id',p.task_id,'status',p.status,'at',p.submitted_at,'amount',p.proposed_compensation)::text
                FROM app.task_proposal p JOIN app.task t ON t.id=p.task_id WHERE {scope} AND p.solver_user_id=@actor AND p.status<>'draft' AND p.submitted_at IS NOT NULL ORDER BY p.submitted_at,p.id LIMIT 10001
                """);
            var reviews=await Rows($"""
                SELECT jsonb_build_object('id',r.id,'task_id',r.task_id,'rating',r.rating,'at',r.created_at)::text
                FROM app.review r JOIN app.task t ON t.id=r.task_id JOIN app.task_assignment a ON a.task_id=t.id
                WHERE {scope} AND r.mode='forge' AND r.status='published' AND r.subject_user_id=@actor
                  AND t.status='completed' AND a.status='completed'
                  AND ((r.author_user_id=a.owner_user_id AND r.subject_user_id=a.solver_user_id) OR (r.author_user_id=a.solver_user_id AND r.subject_user_id=a.owner_user_id))
                ORDER BY r.created_at,r.id LIMIT 10001
                """);
            var skills=publisher?new List<JsonElement>():await Rows("""
                SELECT jsonb_build_object('key','ref:'||s.id::text,'label',s.name)::text FROM app.forge_role_profile f CROSS JOIN LATERAL unnest(f.skill_ids) x(id) JOIN ref.skill s ON s.id=x.id WHERE f.user_id=@actor AND f.role='solver'
                UNION SELECT jsonb_build_object('key','custom:'||lower(regexp_replace(btrim(x.name),'\s+',' ','g')),'label',x.name)::text FROM app.forge_role_profile f CROSS JOIN LATERAL unnest(f.custom_skills)x(name) WHERE f.user_id=@actor AND f.role='solver'
                """);
            var collection=await Rows("SELECT jsonb_build_object('startedAt',started_at)::text FROM app.marketplace_engagement_collection WHERE singleton");
            if(events.Count>20000||assignments.Count>10000||personal.Count>10000||reviews.Count>10000||collection.Count!=1)return Unavailable("A complete bounded analytical source is required.");
            payload=new(){["role"]=role,["start"]=start,["end"]=end,["observedThrough"]=DateTimeOffset.UtcNow,["frequency"]=frequency,
                ["tasks"]=tasks,["events"]=events,["assignments"]=assignments,["personalProposals"]=personal,["reviews"]=reviews,["ownSkills"]=skills,["collection"]=collection,
                ["mySkills"]=query["mySkills"]=="true"};
            await tx.CommitAsync(ct);
        }
        catch(NpgsqlException){return Unavailable();}
        finally{Readers.Release();}
        // Connection/transaction already disposed. Python never waits while retaining a DB slot.
        try
        {
            if(!Uri.TryCreate(config["Analytics:BaseUrl"],UriKind.Absolute,out var baseUri) || baseUri.Scheme is not ("http" or "https"))return Unavailable();
            using var client=clients.CreateClient(ProductionDeployment.AnalyticsClient);
            client.Timeout=TimeSpan.FromSeconds(Math.Clamp(config.GetValue("Analytics:TimeoutSeconds",12),1,60));
            using var response=await client.PostAsJsonAsync(new Uri(baseUri,"/v1/forge/skill-opportunity-intelligence"),payload,ct);
            if(!response.IsSuccessStatusCode)return Unavailable();
            return Results.Ok(await response.Content.ReadFromJsonAsync<JsonElement>(ct));
        }
        catch(Exception e) when(e is HttpRequestException or TaskCanceledException or JsonException){return Unavailable();}
    }
}
