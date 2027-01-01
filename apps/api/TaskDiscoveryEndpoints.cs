using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using Npgsql;

namespace Conflumix.Api;

public static class TaskDiscoveryEndpoints
{
    internal const string PublicWhere = "EXISTS(SELECT 1 FROM app.app_user task_publisher WHERE task_publisher.id=t.owner_user_id AND task_publisher.status='active') AND t.published_at IS NOT NULL AND t.status IN ('published','receiving_proposals','under_review','solver_selected','in_progress','submitted','revision','completed','closed','expired')";
    private const string Available = "t.status IN ('published','receiving_proposals') AND (t.deadline IS NULL OR t.deadline>now()) AND NOT EXISTS(SELECT 1 FROM app.task_assignment aa WHERE aa.task_id=t.id)";
    private const string From = " FROM app.task t LEFT JOIN ref.category c ON c.id=t.category_id LEFT JOIN ref.category parent ON parent.id=c.parent_id LEFT JOIN app.user_profile profile ON profile.user_id=t.owner_user_id LEFT JOIN ref.locality locality ON locality.id=t.locality_id ";
    private const string Projection = """
        jsonb_build_object('id',t.id,'slug',t.slug,'title',t.title,'description',t.description,
        'category',c.name,'categoryId',c.id,'categorySlug',c.slug,'parentCategory',parent.name,
        'skills',COALESCE((SELECT jsonb_agg(jsonb_build_object('id',s.id,'name',s.name,'slug',s.slug) ORDER BY s.name) FROM app.task_required_skill s WHERE s.task_id=t.id),'[]'::jsonb),
        'budget',t.budget_amount,'budgetType',t.budget_type,'currency',t.currency,
        'deadline',t.deadline,'status',t.status,'deadlinePassed',(t.deadline IS NOT NULL AND t.deadline<=now()),'acceptingProposals',
        (t.status IN ('published','receiving_proposals') AND (t.deadline IS NULL OR t.deadline>now()) AND NOT EXISTS(SELECT 1 FROM app.task_assignment aa WHERE aa.task_id=t.id)),
        'owner',profile.display_name,'isOwner',EXISTS(SELECT 1 FROM app.app_user own WHERE own.id=t.owner_user_id AND own.auth_user_id::text=@auth),
        'arrangement',t.arrangement,'locality',coalesce((SELECT name FROM ref.geo_location WHERE id=t.location_id),locality.name),'localityId',locality.id,'locationId',t.location_id,
        'publishedAt',t.published_at,'createdAt',t.created_at,'version',t.version,
        'expectedDeliverable',t.expected_deliverable,'expectedOutcome',t.expected_outcome,'requirements',t.requirements,
        'submissionExpectation',t.submission_expectation,'duration',t.duration,'experienceLevel',t.experience_level,
        'compensationConditions',t.compensation_conditions,'categoryFields',t.category_fields,
        'categoryFieldLabels',coalesce((SELECT jsonb_object_agg(keys.key,d.label) FROM ref.category_attribute_definition d
          CROSS JOIN LATERAL unnest(ARRAY[d.id::text,d.key]||CASE WHEN jsonb_typeof(d.validation->'typed'->'legacyKeys')='array' THEN ARRAY(SELECT jsonb_array_elements_text(d.validation->'typed'->'legacyKeys')) ELSE ARRAY[]::text[] END) keys(key)
          WHERE d.category_id IN(c.id,c.parent_id) AND t.category_fields ? keys.key),'{}'::jsonb),
        'proposalCount',(SELECT count(*) FROM app.task_proposal proposal WHERE proposal.task_id=t.id AND proposal.status<>'draft'),
        'canEdit',t.status IN ('published','receiving_proposals') AND NOT EXISTS(SELECT 1 FROM app.task_assignment aa WHERE aa.task_id=t.id) AND EXISTS(SELECT 1 FROM app.app_user own WHERE own.id=t.owner_user_id AND own.auth_user_id::text=@auth),
        'canClose',t.status IN ('published','receiving_proposals','under_review') AND NOT EXISTS(SELECT 1 FROM app.task_assignment aa WHERE aa.task_id=t.id) AND EXISTS(SELECT 1 FROM app.app_user own WHERE own.id=t.owner_user_id AND own.auth_user_id::text=@auth))::text
        """;

    public static void MapTaskDiscoveryEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/tasks/discovery",Browse).AllowAnonymous();
        app.MapGet("/api/tasks/discovery/analytics",Analytics).AllowAnonymous();
        app.MapGet("/api/tasks/discovery/references",References).AllowAnonymous();
        app.MapGet("/api/tasks/public/{identifier}",Detail).AllowAnonymous();
    }

    private static async Task<IResult> References(ConflumixDatabase db,CancellationToken ct)
    {
        if(db.DataSource is null)return Results.StatusCode(503);
        await using var connection=await db.DataSource.OpenObservedConnectionAsync(ct);await using var cmd=connection.CreateCommand();
        cmd.CommandText="""
            SELECT jsonb_build_object(
              'categories',(SELECT COALESCE(jsonb_agg(jsonb_build_object('id',id,'name',name,'slug',slug,'parentId',parent_id) ORDER BY sort_order,name),'[]') FROM ref.category WHERE mode='forge' AND is_active),
              'skills',(SELECT COALESCE(jsonb_agg(jsonb_build_object('id',id,'name',name,'slug',slug) ORDER BY name),'[]') FROM ref.skill WHERE is_active),
              'localities',(SELECT COALESCE(jsonb_agg(jsonb_build_object('id',id,'name',name,'slug',slug) ORDER BY name),'[]') FROM ref.locality WHERE is_active))::text;
            """;
        return Results.Ok(JsonSerializer.Deserialize<JsonElement>((string)(await cmd.ExecuteScalarAsync(ct))!));
    }

    private static async Task<IResult> Detail(string identifier,ClaimsPrincipal user,HttpResponse response,ConflumixDatabase db,CancellationToken ct)
    {
        response.Headers.CacheControl="private, no-store";
        if(db.DataSource is null)return Results.StatusCode(503);
        if(identifier.Length>160)return Results.NotFound();
        await using var connection=await db.DataSource.OpenObservedConnectionAsync(ct);await using var cmd=connection.CreateCommand();
        cmd.CommandText="SELECT "+Projection+From+" WHERE "+PublicWhere+" AND (t.id::text=@identifier OR t.slug=@identifier) ORDER BY t.id LIMIT 2;";
        cmd.Parameters.AddWithValue("identifier",identifier);cmd.Parameters.AddWithValue("auth",user.FindFirstValue("sub")??"");
        var rows=await Rows(cmd,ct);return rows.Count==1?Results.Ok(rows[0]):Results.NotFound();
    }

    internal static async Task<IResult> Browse(HttpRequest request,ClaimsPrincipal user,ConflumixDatabase db,CancellationToken ct)
    {
        request.HttpContext.Response.Headers.CacheControl="private, no-store";
        if(db.DataSource is null)return Results.StatusCode(503);
        await using var connection=await db.DataSource.OpenObservedConnectionAsync(ct);await using var cmd=connection.CreateCommand();
        var filter=BuildFilter(request,cmd);if(filter.Error is not null)return Results.BadRequest(new {error=filter.Error});
        var referenceError=await ValidateReferences(cmd,ct);if(referenceError is not null)return Results.BadRequest(new {error=referenceError});
        cmd.Parameters.AddWithValue("auth",user.FindFirstValue("sub")??"");
        await using var transaction=await connection.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead,ct);cmd.Transaction=transaction;
        cmd.CommandText="SELECT count(*)"+From+" WHERE "+filter.Where;
        var total=(long)(await cmd.ExecuteScalarAsync(ct))!;
        cmd.CommandText="SELECT "+Projection+From+" WHERE "+filter.Where+" ORDER BY "+filter.Sort+" LIMIT @take OFFSET @offset;";
        cmd.Parameters.AddWithValue("take",filter.Size);cmd.Parameters.AddWithValue("offset",(filter.Page-1)*filter.Size);
        var rows=await Rows(cmd,ct);await transaction.CommitAsync(ct);
        return Results.Ok(new {items=rows,total,page=filter.Page,pageSize=filter.Size,hasMore=(long)filter.Page*filter.Size<total});
    }

    private static async Task<IResult> Analytics(HttpRequest request,ConflumixDatabase db,IConfiguration config,IHttpClientFactory clients,CancellationToken ct)
    {
        if(db.DataSource is null)return Results.StatusCode(503);
        List<JsonElement> rows;
        {
        await using var connection=await db.DataSource.OpenObservedConnectionAsync(ct);await using var cmd=connection.CreateCommand();
        var filter=BuildFilter(request,cmd);if(filter.Error is not null)return Results.BadRequest(new {error=filter.Error});
        var referenceError=await ValidateReferences(cmd,ct);if(referenceError is not null)return Results.BadRequest(new {error=referenceError});
        cmd.CommandText="SELECT jsonb_build_object('id',t.id,'budget',t.budget_amount,'budgetType',t.budget_type,'currency',t.currency,'category',c.name,'skills',COALESCE((SELECT jsonb_agg(DISTINCT s.name) FROM app.task_required_skill s WHERE s.task_id=t.id),'[]'),'skillDeclarations',COALESCE((SELECT jsonb_agg(jsonb_build_object('key',s.skill_key,'label',s.name)) FROM app.task_required_skill s WHERE s.task_id=t.id),'[]'))::text"+From+" WHERE "+filter.Where+" LIMIT 10001;";
        rows=await Rows(cmd,ct);if(rows.Count>10000)return Results.Problem(statusCode:503,title:"Refine filters for analytical processing");
        }
        if(!Uri.TryCreate(config["Analytics:BaseUrl"],UriKind.Absolute,out var uri))return Results.Problem(statusCode:503,title:"Discovery analytics is not configured");
        using var http=clients.CreateClient(ProductionDeployment.AnalyticsClient);http.Timeout=TimeSpan.FromSeconds(15);
        try {using var response=await http.PostAsJsonAsync(new Uri(uri,"/forge/discovery-summary"),new {tasks=rows},ct);
            if(!response.IsSuccessStatusCode)return Results.Problem(statusCode:503,title:"Discovery analytics unavailable");
            return Results.Ok(await response.Content.ReadFromJsonAsync<JsonElement>(ct));}
        catch(HttpRequestException){return Results.Problem(statusCode:503,title:"Discovery analytics unavailable");}
        catch(TaskCanceledException) when(!ct.IsCancellationRequested){return Results.Problem(statusCode:503,title:"Discovery analytics timed out");}
    }

    private static async Task<List<JsonElement>> Rows(NpgsqlCommand cmd,CancellationToken ct)
    { await using var reader=await cmd.ExecuteReaderAsync(ct);var rows=new List<JsonElement>();while(await reader.ReadAsync(ct))rows.Add(JsonAttributeValues.WireRecord(JsonSerializer.Deserialize<JsonElement>(reader.GetString(0)),"categoryFields"));return rows; }

    private static async Task<string?> ValidateReferences(NpgsqlCommand cmd,CancellationToken ct)
    {
        if(!await GeographicScope.Valid(cmd,ct))return "Unknown or retired location.";
        if(cmd.Parameters.Contains("category")){cmd.CommandText="SELECT EXISTS(SELECT 1 FROM ref.category WHERE mode='forge' AND is_active AND (id::text=@category OR slug=@category));";if(!(bool)(await cmd.ExecuteScalarAsync(ct))!)return "Category is unavailable.";}
        if(cmd.Parameters.Contains("locality")){cmd.CommandText="SELECT EXISTS(SELECT 1 FROM ref.locality WHERE is_active AND (id::text=@locality OR slug=@locality));";if(!(bool)(await cmd.ExecuteScalarAsync(ct))!)return "Locality is unavailable.";}
        if(cmd.Parameters.Contains("skills")){cmd.CommandText="SELECT count(*)::int FROM ref.skill WHERE is_active AND (id::text=ANY(@skills) OR slug=ANY(@skills));";if((int)(await cmd.ExecuteScalarAsync(ct))! != ((string[])cmd.Parameters["skills"].Value!).Length)return "One or more skill filters are unavailable.";}
        return null;
    }

    private sealed record Filter(string Where,string Sort,int Page,int Size,string? Error=null);
    private static Filter BuildFilter(HttpRequest request,NpgsqlCommand cmd)
    {
        var q=request.Query;string Value(string key)=>q[key].ToString().Trim();
        var clauses=new List<string>{PublicWhere,GeographicScope.Predicate("t",true)};
        if(!GeographicScope.Bind(q,cmd))return new("","",1,6,"Invalid location identifier.");
        Filter Invalid(string message)=>new("","",1,6,message);
        var page=1;var size=6;
        if(q.ContainsKey("page")&&(!int.TryParse(Value("page"),out page)||page<1||page>100000))return Invalid("Invalid page.");
        if(q.ContainsKey("pageSize")&&(!int.TryParse(Value("pageSize"),out size)||size<1||size>48))return Invalid("Page size must be 1 to 48.");
        var search=Value("q");if(search.Length>200)return Invalid("Search is too long.");
        if(search.Length>0){clauses.Add("(strpos(lower(t.title),@search)>0 OR strpos(lower(t.description),@search)>0 OR strpos(lower(c.name),@search)>0 OR strpos(lower(parent.name),@search)>0 OR EXISTS(SELECT 1 FROM app.task_required_skill s WHERE s.task_id=t.id AND strpos(lower(s.name),@search)>0))");cmd.Parameters.AddWithValue("search",search.ToLowerInvariant());}
        var category=Value("category");if(category.Length>100)return Invalid("Invalid category.");
        if(category.Length>0){clauses.Add("(c.id::text=@category OR c.slug=@category OR parent.id::text=@category OR parent.slug=@category)");cmd.Parameters.AddWithValue("category",category);}
        var skills=Value("skills").Split(',',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries).Distinct().ToArray();
        if(skills.Length>12||skills.Any(s=>s.Length>100))return Invalid("Invalid skill filters.");
        if(skills.Length>0){clauses.Add("(SELECT count(DISTINCT s.id) FROM app.task_required_skill s WHERE s.task_id=t.id AND (s.id::text=ANY(@skills) OR s.slug=ANY(@skills)))=cardinality(@skills)");cmd.Parameters.AddWithValue("skills",skills);}
        decimal? min=null,max=null;
        if(Value("minBudget").Length>0){if(!decimal.TryParse(Value("minBudget"),NumberStyles.Number,CultureInfo.InvariantCulture,out var v)||v<0)return Invalid("Invalid minimum budget.");min=v;}
        if(Value("maxBudget").Length>0){if(!decimal.TryParse(Value("maxBudget"),NumberStyles.Number,CultureInfo.InvariantCulture,out var v)||v<0)return Invalid("Invalid maximum budget.");max=v;}
        switch(Value("budget")){case "":break;case "under-5000":clauses.Add("t.budget_amount<5000");break;case "5000-10000":clauses.Add("t.budget_amount BETWEEN 5000 AND 10000");break;case "over-10000":clauses.Add("t.budget_amount>10000");break;default:return Invalid("Invalid budget filter.");}
        if(min>max)return Invalid("Minimum budget must not exceed maximum.");
        if(min.HasValue){clauses.Add("t.budget_amount>=@min");cmd.Parameters.AddWithValue("min",min.Value);}if(max.HasValue){clauses.Add("t.budget_amount<=@max");cmd.Parameters.AddWithValue("max",max.Value);}
        switch(Value("deadline")){case "":break;case "7-days":clauses.Add("t.deadline>now() AND t.deadline<=now()+interval '7 days'");break;case "30-days":clauses.Add("t.deadline>now() AND t.deadline<=now()+interval '30 days'");break;case "later":clauses.Add("t.deadline>now()+interval '30 days'");break;default:return Invalid("Invalid deadline range.");}
        var arrangement=Value("arrangement");if(arrangement.Length>0){if(arrangement is not ("remote" or "local" or "hybrid"))return Invalid("Invalid arrangement.");clauses.Add("t.arrangement=@arrangement");cmd.Parameters.AddWithValue("arrangement",arrangement);}
        var locality=Value("locality");if(locality.Length>100)return Invalid("Invalid locality.");if(locality.Length>0){clauses.Add("(locality.id::text=@locality OR locality.slug=@locality)");cmd.Parameters.AddWithValue("locality",locality);}
        var status=Value("status");if(status.Length>0){if(status=="open")clauses.Add("("+Available+")");else if(status=="expired")clauses.Add("(t.status='expired' OR (t.status IN ('published','receiving_proposals') AND t.deadline<=now()))");else {status=status switch{"reviewing"=>"under_review","in-progress"=>"in_progress",_=>status};if(status is not ("published" or "receiving_proposals" or "under_review" or "solver_selected" or "in_progress" or "submitted" or "revision" or "completed" or "closed" or "cancelled"))return Invalid("Invalid public task status.");clauses.Add("t.status=@status");cmd.Parameters.AddWithValue("status",status);}}
        var sort=Value("sort") switch {"" or "newest"=>"t.published_at DESC,t.id", "deadline"=>"t.deadline ASC NULLS LAST,t.id", "budget-high"=>"t.budget_amount DESC NULLS LAST,t.id", "budget-low"=>"t.budget_amount ASC NULLS LAST,t.id", _=>""};
        if(sort.Length==0)return Invalid("Invalid sorting option.");
        return new(string.Join(" AND ",clauses),sort,page,size);
    }
}
