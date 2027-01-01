using System.Security.Claims;
using System.Text.Json;
using Npgsql;

namespace Conflumix.Api;

public static class TaskAnalyticsEndpoints
{
    public static void MapTaskAnalyticsEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/tasks/analytics/marketplace",Marketplace).RequireAuthorization().RequireRateLimiting("forge");
        app.MapGet("/api/tasks/analytics/proposals",Proposals).RequireAuthorization().RequireRateLimiting("forge");
        app.MapGet("/api/tasks/analytics/payments",Payments).RequireAuthorization().RequireRateLimiting("forge");
    }

    // Keep SQL boundaries inside the literal: a closing raw string removes its
    // trailing newline, so concatenating predicates could produce WHEREt/ANDp.
    public static string MarketplaceRowsSql(IReadOnlyList<string> clauses) => $"""
        SELECT jsonb_build_object('id',t.id,'status',t.status,'publishedAt',t.published_at,
            'completedAt',completion.completed_at,'deadline',t.deadline,'budget',t.budget_amount,
            'budgetType',t.budget_type,'currency',t.currency,'category',c.name,'assignmentId',a.id,
            'proposalCount',(SELECT count(*) FROM app.task_proposal p WHERE p.task_id=t.id AND p.status<>'draft'),
            'skills',COALESCE((SELECT jsonb_agg(DISTINCT s.name) FROM app.task_required_skill s WHERE s.task_id=t.id),'[]'),
            'skillDeclarations',COALESCE((SELECT jsonb_agg(jsonb_build_object('key',s.skill_key,'label',s.name)) FROM app.task_required_skill s WHERE s.task_id=t.id),'[]'),
            'proposalDates',COALESCE((SELECT jsonb_agg(p.submitted_at) FROM app.task_proposal p WHERE p.task_id=t.id AND p.submitted_at IS NOT NULL),'[]'))::text
        FROM app.task t LEFT JOIN ref.category c ON c.id=t.category_id LEFT JOIN ref.locality l ON l.id=t.locality_id
        LEFT JOIN app.task_assignment a ON a.task_id=t.id
        LEFT JOIN app.task_completion completion ON completion.task_id=t.id AND completion.outcome='completed'
        WHERE {string.Join(" AND ",clauses)} ORDER BY t.published_at,t.id LIMIT 10001;
        """;

    // Same completion fields as ForgeProfileEndpoints.Complete; account eligibility
    // follows its identity gate. Declarations measure profiles, not live capacity.
    public const string SkillAvailabilitySql = """
        WITH eligible AS (
          SELECT f.user_id,f.skill_ids,f.custom_skills FROM app.forge_role_profile f
          JOIN app.user_profile p ON p.user_id=f.user_id JOIN app.app_user u ON u.id=f.user_id
          JOIN app.uploaded_asset a ON a.id=p.avatar_asset_id AND a.owner_user_id=f.user_id
            AND a.deleted_at IS NULL AND a.purpose='profile_avatar'
          WHERE f.role='solver' AND u.status NOT IN ('suspended','deleted')
            AND nullif(btrim(p.full_name),'') IS NOT NULL AND nullif(btrim(p.phone),'') IS NOT NULL
            AND nullif(btrim(p.city),'') IS NOT NULL AND nullif(btrim(f.whatsapp),'') IS NOT NULL
            AND nullif(btrim(f.introduction),'') IS NOT NULL
            AND cardinality(f.category_ids)+cardinality(f.custom_categories)>0
            AND cardinality(f.skill_ids)+cardinality(f.custom_skills)>0
        ), declarations AS (
          SELECT DISTINCT e.user_id,'ref:'||s.id::text AS key,s.name AS label
          FROM eligible e CROSS JOIN LATERAL unnest(e.skill_ids) x(id) JOIN ref.skill s ON s.id=x.id
          UNION
          SELECT DISTINCT e.user_id,
            COALESCE('ref:'||s.id::text,'custom:'||lower(regexp_replace(btrim(x.name),'\s+',' ','g'))),
            COALESCE(s.name,lower(regexp_replace(btrim(x.name),'\s+',' ','g'))||' (custom)')
          FROM eligible e CROSS JOIN LATERAL unnest(e.custom_skills) x(name)
          LEFT JOIN ref.skill s ON lower(regexp_replace(btrim(s.name),'\s+',' ','g'))=lower(regexp_replace(btrim(x.name),'\s+',' ','g'))
          WHERE nullif(btrim(x.name),'') IS NOT NULL
        )
        SELECT jsonb_build_object('key',key,'skill',min(label),'profiles',count(DISTINCT user_id))::text
        FROM declarations GROUP BY key ORDER BY key LIMIT 10001;
        """;

    public static string ProposalRowsSql(bool forOwner) => $"""
        SELECT jsonb_build_object('id',p.id,'status',p.status,'proposedCompensation',p.proposed_compensation,
            'currency',p.currency,'budgetType',t.budget_type,'submittedAt',p.submitted_at,'assignmentId',a.id,'pricingMode',p.pricing_mode,'offeredAmount',p.offered_amount,'minimumAmount',p.minimum_amount,'preferredAmount',p.preferred_amount,'maximumAmount',p.maximum_amount,'agreedAmount',a.agreed_compensation,'finalPrice',f.amount,'confirmationStatus',f.status)::text
        FROM app.task_proposal p JOIN app.task t ON t.id=p.task_id
        LEFT JOIN app.task_assignment a ON a.proposal_id=p.id
        LEFT JOIN LATERAL (SELECT amount,status FROM app.forge_price_confirmation WHERE proposal_id=p.id ORDER BY created_at DESC,id DESC LIMIT 1) f ON true
        WHERE p.status<>'draft' AND {(forOwner ? "p.task_id=@task AND t.owner_user_id=@actor" : "p.solver_user_id=@actor")}
        ORDER BY p.submitted_at,p.id LIMIT 10001;
        """;

    private static async Task<IResult> Marketplace(HttpRequest request,DateOnly? from,DateOnly? to,string? category,string? skill,string? status,string? locality,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,IConfiguration config,IHttpClientFactory clients,CancellationToken ct)
    {
        var profile=await profiles.EnsureAsync(user,ct);if(profile is null)return Results.Unauthorized();if(profile.Status is "suspended" or "deleted")return Results.Forbid();
        if(db.DataSource is null)return Unavailable();
        if((from.HasValue&&to.HasValue&&from>to)||to==DateOnly.MaxValue)return Results.BadRequest(new {error="Choose a supported start and end date."});
        if((category?.Length??0)>100||(skill?.Length??0)>100||(locality?.Length??0)>100)return Results.BadRequest(new {error="Analytical filters must be at most 100 characters."});
        if(status is not (null or "" or "published" or "receiving_proposals" or "under_review" or "solver_selected" or "in_progress" or "submitted" or "revision" or "completed" or "closed" or "expired"))return Results.BadRequest(new {error="Unsupported analytical task status."});
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);await using var q=c.CreateCommand();
        if(!GeographicScope.Bind(request.Query,q))return Results.BadRequest(new{error="Invalid geographic filter."});if(!await GeographicScope.Valid(q,ct))return Results.BadRequest(new{error="Unknown or retired location."});
        var clauses=new List<string>{"t.published_at IS NOT NULL","t.status IN ('published','receiving_proposals','under_review','solver_selected','in_progress','submitted','revision','completed','closed','expired')"};
        if(from.HasValue){clauses.Add("t.published_at>=@from");q.Parameters.AddWithValue("from",new DateTimeOffset(from.Value.ToDateTime(TimeOnly.MinValue),TimeSpan.Zero));}
        if(to.HasValue){clauses.Add("t.published_at<@to");q.Parameters.AddWithValue("to",new DateTimeOffset(to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue),TimeSpan.Zero));}
        if(!string.IsNullOrEmpty(category)){clauses.Add("(c.slug=@category OR c.id::text=@category OR c.name=@category)");q.Parameters.AddWithValue("category",category);}
        if(!string.IsNullOrEmpty(skill)){clauses.Add("EXISTS(SELECT 1 FROM app.task_required_skill s WHERE s.task_id=t.id AND (s.slug=@skill OR s.id::text=@skill OR s.name=@skill))");q.Parameters.AddWithValue("skill",skill);}
        if(!string.IsNullOrEmpty(locality)){clauses.Add("(l.slug=@locality OR l.id::text=@locality OR l.name=@locality)");q.Parameters.AddWithValue("locality",locality);}
        if(!string.IsNullOrEmpty(status)){clauses.Add("t.status=@status");q.Parameters.AddWithValue("status",status);}
        clauses.Add(GeographicScope.Predicate("t",true));
        q.CommandText=MarketplaceRowsSql(clauses);
        var rows=await Rows(q,ct);if(rows.Count>10000)return Results.Problem(statusCode:503,title:"Refine the analytical date range or filters");
        q.Parameters.Clear();GeographicScope.Bind(request.Query,q);q.CommandText=SkillAvailabilitySql.Replace("WHERE f.role='solver'","WHERE (@geo IS NULL OR f.location_id IN(SELECT id FROM ref.geo_descendants(@geo))) AND f.role='solver'",StringComparison.Ordinal);
        var availability=await Rows(q,ct);
        if(availability.Count>10000)return Results.Problem(statusCode:503,title:"Skill analytical dataset exceeds the supported bound");
        await c.CloseAsync();
        return await Forward("/forge/insights",new {tasks=rows,availability},config,clients,ct);
    }

    private static async Task<IResult> Proposals(Guid? taskId,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,IConfiguration config,IHttpClientFactory clients,CancellationToken ct)
    {
        var profile=await profiles.EnsureAsync(user,ct);if(profile is null)return Results.Unauthorized();if(profile.Status is "suspended" or "deleted")return Results.Forbid();if(db.DataSource is null)return Unavailable();
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);await using var q=c.CreateCommand();q.Parameters.AddWithValue("actor",profile.AccountId);
        if(taskId.HasValue)
        {
            q.CommandText="SELECT EXISTS(SELECT 1 FROM app.task WHERE id=@task AND owner_user_id=@actor);";q.Parameters.AddWithValue("task",taskId.Value);
            if(!(bool)(await q.ExecuteScalarAsync(ct))!)return Results.NotFound();
        }
        q.CommandText=ProposalRowsSql(taskId.HasValue);
        var rows=await Rows(q,ct);if(rows.Count>10000)return Results.Problem(statusCode:503,title:"Proposal analytical dataset exceeds the supported bound");
        await c.CloseAsync();
        return await Forward("/forge/proposal-summary",new {proposals=rows,includeComparison=taskId.HasValue},config,clients,ct);
    }

    private static async Task<IResult> Payments(string role,ClaimsPrincipal user,ProfileStore profiles,
        ConflumixDatabase db,IConfiguration config,IHttpClientFactory clients,CancellationToken ct)
    {
        if(role is not ("publisher" or "solver"))return Results.BadRequest(new{error="Choose a FORGE role."});
        var actor=await profiles.EnsureAsync(user,ct);if(actor is not {Status:"active"})return Results.Unauthorized();
        if(db.DataSource is null)return Unavailable();
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);
        await using var q=new NpgsqlCommand("""
            SELECT jsonb_build_object('id',a.id,'status',a.status,'currency',a.currency,
              'agreedAmount',a.agreed_compensation,'paymentState',p.state,'amountMinor',p.amount_minor)::text
            FROM app.task_assignment a LEFT JOIN app.payment p ON p.forge_assignment_id=a.id AND p.mode='forge'
            WHERE (@publisher AND a.owner_user_id=@actor) OR (NOT @publisher AND a.solver_user_id=@actor)
            ORDER BY a.assigned_at,a.id LIMIT 10001
            """,c);
        q.Parameters.AddWithValue("actor",actor.AccountId);q.Parameters.AddWithValue("publisher",role=="publisher");
        var rows=await Rows(q,ct);if(rows.Count>10000)return Results.Problem(statusCode:503,title:"Payment dataset exceeds supported bound");
        await c.CloseAsync();
        return await Forward("/forge/payment-summary",new{assignments=rows},config,clients,ct);
    }

    private static async Task<List<JsonElement>> Rows(NpgsqlCommand q,CancellationToken ct)
    {
        await using var r=await q.ExecuteReaderAsync(ct);var rows=new List<JsonElement>();while(await r.ReadAsync(ct))rows.Add(JsonSerializer.Deserialize<JsonElement>(r.GetString(0)));return rows;
    }
    private static async Task<IResult> Forward(string path,object body,IConfiguration config,IHttpClientFactory clients,CancellationToken ct)
    {
        if(!Uri.TryCreate(config["Analytics:BaseUrl"],UriKind.Absolute,out var uri)||uri.Scheme is not ("http" or "https"))return Unavailable();
        using var http=clients.CreateClient(ProductionDeployment.AnalyticsClient);http.Timeout=TimeSpan.FromSeconds(Math.Clamp(config.GetValue("Analytics:TimeoutSeconds",12),1,60));
        try
        {
            using var response=await http.PostAsJsonAsync(new Uri(uri,path),body,ct);
            if(!response.IsSuccessStatusCode)return Unavailable();return Results.Ok(await response.Content.ReadFromJsonAsync<JsonElement>(ct));
        }
        catch(HttpRequestException){return Unavailable();}
        catch(JsonException){return Unavailable();}
        catch(TaskCanceledException) when(!ct.IsCancellationRequested){return Results.Problem(statusCode:503,title:"FORGE analytics timed out");}
    }
    private static IResult Unavailable()=>Results.Problem(statusCode:503,title:"FORGE analytics unavailable",detail:"Recorded analytics are temporarily unavailable. Operational task pages remain available.");
}
