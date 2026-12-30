using System.Data;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using Npgsql;
using NpgsqlTypes;

namespace Conflumix.Api;

public static class AccountHistoryEndpoints
{
    public static void MapAccountHistoryEndpoints(this IEndpointRouteBuilder app)
    {
        var g=app.MapGroup("/api/account").RequireAuthorization().RequireRateLimiting("seller");
        g.MapGet("/activity",Activity);g.MapGet("/exchanges",Exchanges);g.MapGet("/transactions",Transactions);
        g.MapGet("/reviews",Reviews);g.MapGet("/summary",Summary);g.MapGet("/analytics",Analytics);
    }
    private static Task<IResult> Exchanges(HttpRequest request,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,HttpContext context,CancellationToken ct)
    {
        var filters=Parse(request.Query);
        return filters is null?Task.FromResult<IResult>(Results.BadRequest()):Page(AccountReadModels.Activity,"AND mode IN ('trove','reuse','forge','haven')",filters,user,profiles,db,context,ct);
    }
    public sealed record Filters(int Page,int PageSize,string Mode,string Status,string Kind,string Direction,
        DateTime? From,DateTime? Until,string Tab);
    public static Filters? Parse(IQueryCollection query)
    {
        string Value(string key,string fallback="")=>query.TryGetValue(key,out var v)&&v.Count==1?v.ToString():fallback;
        if(query.Any(x=>x.Value.Count!=1)||query.Keys.Any(k=>k is not ("page" or "pageSize" or "mode" or "status" or "kind" or "direction" or "from" or "to" or "tab")))return null;
        if(!int.TryParse(Value("page","1"),out var page)||page is <1 or >10000||
            !int.TryParse(Value("pageSize","20"),out var size)||size is <1 or >50)return null;
        var mode=Value("mode");var status=Value("status");var kind=Value("kind");var direction=Value("direction");var tab=Value("tab","received");
        if(mode is not ("" or "trove" or "reuse" or "forge" or "haven" or "account")||
            direction is not ("" or "incoming" or "outgoing")||tab is not ("received" or "submitted" or "pending")||
            status.Length>60||kind.Length>60)return null;
        DateTime? Date(string key,bool end){var value=Value(key);if(value=="")return null;
            if(!DateOnly.TryParseExact(value,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var date)||date.Year is <1900 or >9998)throw new FormatException();
            return new DateTimeOffset((end?date.AddDays(1):date).ToDateTime(TimeOnly.MinValue),TimeSpan.FromHours(5)).UtcDateTime;}
        try{var from=Date("from",false);var until=Date("to",true);if(from>=until)return null;return new(page,size,mode,status,kind,direction,from,until,tab);}catch(FormatException){return null;}
    }
    const string Filter="""
        (@mode='' OR mode=@mode) AND (@status='' OR status=@status)
        AND (@kind='' OR kind=@kind) AND (@from IS NULL OR occurred_at>=@from)
        AND (@until IS NULL OR occurred_at<@until)
        """;
    static IResult Invalid()=>Results.BadRequest(new{error="Choose valid marketplace, date, status and pagination filters."});
    static void Parameters(NpgsqlCommand q,Guid actor,Filters f)
    {
        q.Parameters.AddWithValue("actor",actor);q.Parameters.AddWithValue("mode",f.Mode);q.Parameters.AddWithValue("status",f.Status);
        q.Parameters.AddWithValue("kind",f.Kind);q.Parameters.AddWithValue("direction",f.Direction);q.Parameters.AddWithValue("tab",f.Tab);
        q.Parameters.AddWithValue("size",f.PageSize);q.Parameters.AddWithValue("offset",(f.Page-1)*f.PageSize);
        q.Parameters.Add("from",NpgsqlDbType.TimestampTz).Value=(object?)f.From??DBNull.Value;
        q.Parameters.Add("until",NpgsqlDbType.TimestampTz).Value=(object?)f.Until??DBNull.Value;
    }
    internal static async Task<string?> ReadJson(NpgsqlConnection c,NpgsqlTransaction tx,string sql,Guid actor,Filters f,CancellationToken ct)
    {await using var q=new NpgsqlCommand(sql,c,tx);Parameters(q,actor,f);return (string?)await q.ExecuteScalarAsync(ct);}
    public const string TransitionActivity=" UNION ALL SELECT 'acquisition-transition:'||id,source_mode,'item_transition','Acquisition transition to '||CASE WHEN target_mode='haven' THEN 'HAVEN' ELSE 'RELAY' END,created_at,state,'/account/items/'||source_id||'/lifecycle',quantity::text||' units; destination draft linkage is not fulfillment' FROM app.acquisition_transition WHERE owner_user_id=@actor";
    // Sources and extra clauses are authored SQL, never values supplied by an HTTP caller.
    public static string HistorySql(string source,string extra)=>$$"""
        WITH source AS ({{source}}), filtered AS (SELECT * FROM source WHERE {{Filter}} {{extra}}),
        page AS (SELECT * FROM filtered ORDER BY occurred_at DESC NULLS LAST,id DESC LIMIT @size OFFSET @offset)
        SELECT jsonb_build_object('items',coalesce((SELECT jsonb_agg(to_jsonb(page) ORDER BY occurred_at DESC NULLS LAST,id DESC) FROM page),'[]'::jsonb),
          'total',(SELECT count(*) FROM filtered),'page',@offset/@size+1,'pageSize',@size)::text
        """;
    static async Task<IResult> Page(string source,string extra,Filters f,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,HttpContext context,CancellationToken ct)
    {
        if(db.DataSource is null)return Results.StatusCode(503);var actor=await AccountProfileEndpoints.Identity(user,profiles,ct);if(actor is null)return Results.Unauthorized();
        context.Response.Headers.CacheControl="private, no-store";
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);await using var tx=await c.BeginTransactionAsync(IsolationLevel.RepeatableRead,ct);
        await HavenOrganizationEndpoints.Actor(c,tx,actor.AccountId,ct);
        if(source==AccountReadModels.Activity&&await OwnedItemEndpoints.Ready(c,tx,ct)){
            await OwnedItemEndpoints.Actor(c,tx,actor.AccountId,ct);
            source+=TransitionActivity;
        }
        var sql=HistorySql(source,extra);
        var json=await ReadJson(c,tx,sql,actor.AccountId,f,ct);await tx.CommitAsync(ct);return AccountProfileEndpoints.Json(json);
    }
    // Need publication is persisted as creation-in-published or a status change to published.
    public const string PublishedNeedFilter="AND mode='haven' AND status='published' AND kind IN ('need_created','need_status_changed')";
    static Task<IResult> Activity(HttpRequest request,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,HttpContext context,CancellationToken ct)
    {
        var f=Parse(request.Query);if(f is null)return Task.FromResult(Invalid());
        return f.Kind=="need_published"
            ?Page(AccountReadModels.Activity,PublishedNeedFilter,f with{Kind=""},user,profiles,db,context,ct)
            :Page(AccountReadModels.Activity,"",f,user,profiles,db,context,ct);
    }
    // Alias names allow one bounded filter implementation over domain-specific projections.
    static readonly string TransactionSource=$"SELECT t.*,payment_status AS status,CASE WHEN refunded>0 THEN 'refund' ELSE kind END AS filter_kind FROM ({AccountReadModels.Transactions}) t";
    static Task<IResult> Transactions(HttpRequest request,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,HttpContext context,CancellationToken ct)
    {
        var f=Parse(request.Query);if(f is null)return Task.FromResult(Invalid());
        if(f.Kind=="refund")return Page(TransactionSource,"AND refunded>0 AND (@direction='' OR direction=@direction)",f with{Kind=""},user,profiles,db,context,ct);
        return Page(TransactionSource,"AND (@direction='' OR direction=@direction)",f,user,profiles,db,context,ct);
    }
    static Task<IResult> Reviews(HttpRequest request,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,HttpContext context,CancellationToken ct)
    {var f=Parse(request.Query);return f is null?Task.FromResult(Invalid()):Page($"SELECT r.*,'review'::text AS kind FROM ({(f.Tab=="pending"?AccountReviewReadModels.Pending:AccountReviewReadModels.Reviews)}) r","AND direction=@tab",f,user,profiles,db,context,ct);}

    public static readonly string SummarySql=$$"""
        WITH transactions AS ({{AccountReadModels.Transactions}}), activity AS ({{AccountReadModels.Activity}}),
        reviews AS ({{AccountReadModels.Reviews}}), pending AS ({{AccountReadModels.PendingReviews}})
        SELECT jsonb_build_object(
          'financial',coalesce((SELECT jsonb_agg(x) FROM (SELECT currency,count(*) AS "transactionCount",
            coalesce(sum(amount) FILTER(WHERE kind='purchase' AND business_status NOT IN ('cancelled','failed')),0) AS "purchaseValue",
            coalesce(sum(amount) FILTER(WHERE kind='sale' AND business_status='completed'),0) AS "completedSalesValue",
            coalesce(sum(amount) FILTER(WHERE mode='forge' AND business_status<>'cancelled'),0) AS "agreedCompensation",
            coalesce(sum(payment_amount) FILTER(WHERE direction='outgoing' AND payment_status IN ('offline_recorded','sandbox_confirmed')),0) AS "confirmedOutgoing",
            coalesce(sum(payment_amount) FILTER(WHERE direction='incoming' AND payment_status IN ('offline_recorded','sandbox_confirmed')),0) AS "recordedIncoming",
            coalesce(sum(payment_amount) FILTER(WHERE payment_status='sandbox_confirmed'),0) AS "sandboxConfirmed",
            coalesce(sum(payment_amount) FILTER(WHERE direction='incoming' AND payment_status='offline_recorded'),0) AS "offlineIncoming",
            coalesce(sum(refunded),0) AS "recordedRefunds",
            coalesce(sum(amount) FILTER(WHERE direction='outgoing' AND business_status NOT IN ('cancelled','failed')
              AND payment_status NOT IN ('offline_recorded','sandbox_confirmed') AND (mode<>'forge' OR business_status='completed')),0) AS "pendingOutgoing"
            FROM transactions GROUP BY currency) x),'[]'::jsonb),
          'recent',coalesce((SELECT jsonb_agg(x ORDER BY occurred_at DESC,id DESC) FROM (SELECT * FROM activity ORDER BY occurred_at DESC,id DESC LIMIT 6) x),'[]'::jsonb),
          'participation',coalesce((SELECT jsonb_agg(x) FROM (SELECT mode,count(*) AS count FROM activity GROUP BY mode) x),'[]'::jsonb),
          'reviews',jsonb_build_object('received',(SELECT count(*) FROM reviews WHERE direction='received'),
            'submitted',(SELECT count(*) FROM reviews WHERE direction='submitted'),'pending',(SELECT count(*) FROM pending)),
          'roles',jsonb_build_object('publisher',EXISTS(SELECT 1 FROM app.forge_role_profile WHERE user_id=@actor AND role='publisher'),
            'solver',EXISTS(SELECT 1 FROM app.forge_role_profile WHERE user_id=@actor AND role='solver'),
            'organization',EXISTS(SELECT 1 FROM app.haven_organization_profile p JOIN app.organization o ON o.id=p.organization_id
              JOIN app.organization_member m ON m.organization_id=o.id AND m.user_id=@actor AND m.status='active' AND m.role='owner'
              WHERE p.owner_user_id=@actor AND p.completed_at IS NOT NULL AND o.verification_status NOT IN ('suspended','rejected'))),
          'coverage',jsonb_build_object('monetaryHaven',false,'solverPayouts',false,'historicalEvents','Only retained source events; no history is invented'))::text
        """;
    static async Task<IResult> Summary(ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,HttpContext context,CancellationToken ct)
    {
        if(db.DataSource is null)return Results.StatusCode(503);var actor=await AccountProfileEndpoints.Identity(user,profiles,ct);if(actor is null)return Results.Unauthorized();
        context.Response.Headers.CacheControl="private, no-store";await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);
        await using var tx=await c.BeginTransactionAsync(IsolationLevel.RepeatableRead,ct);await HavenOrganizationEndpoints.Actor(c,tx,actor.AccountId,ct);
        var json=await ReadJson(c,tx,SummarySql,actor.AccountId,new(1,20,"","","","",null,null,"received"),ct);
        await tx.CommitAsync(ct);
        var result=System.Text.Json.Nodes.JsonNode.Parse(json!);
        result!["sellerAccess"]=JsonSerializer.SerializeToNode(actor.SellerAccess,JsonSerializerOptions.Web);
        // Role records can remain after a required shared field is removed. Use the existing eligibility rules.
        result["roles"]!["publisher"]=await ForgeProfileEndpoints.Complete(c,null,actor.AccountId,"publisher",ct);
        result["roles"]!["solver"]=await ForgeProfileEndpoints.Complete(c,null,actor.AccountId,"solver",ct);
        return Results.Content(result.ToJsonString(),"application/json");
    }
    public static readonly string AnalyticsSql=$$"""
            WITH transactions AS ({{AccountReadModels.Transactions}}), activity AS ({{AccountReadModels.Activity}}), reviews AS ({{AccountReadModels.Reviews}})
            SELECT jsonb_build_object('months',coalesce((SELECT jsonb_agg(x) FROM (SELECT
              to_char(coalesce(payment_at,occurred_at) AT TIME ZONE 'Asia/Karachi','YYYY-MM') AS month,currency,direction,
              sum(payment_amount)::text AS amount,count(*) AS count FROM transactions
              WHERE payment_status IN ('offline_recorded','sandbox_confirmed')
              GROUP BY 1,2,3 ORDER BY 1,2,3) x),'[]'::jsonb),
              'activity',coalesce((SELECT jsonb_agg(x) FROM (SELECT mode,count(*) AS count FROM activity GROUP BY mode) x),'[]'::jsonb),
              'ratings',coalesce((SELECT jsonb_agg(x) FROM (SELECT mode,direction,rating,count(*) AS count FROM reviews
                WHERE rating IS NOT NULL GROUP BY mode,direction,rating) x),'[]'::jsonb))::text
            """;
    static async Task<IResult> Analytics(ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,HttpContext context,IHttpClientFactory clients,IConfiguration config,CancellationToken ct)
    {
        if(db.DataSource is null)return Results.StatusCode(503);var actor=await AccountProfileEndpoints.Identity(user,profiles,ct);if(actor is null)return Results.Unauthorized();
        context.Response.Headers.CacheControl="private, no-store";await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);
        await using var tx=await c.BeginTransactionAsync(IsolationLevel.RepeatableRead,ct);await HavenOrganizationEndpoints.Actor(c,tx,actor.AccountId,ct);
        var json=await ReadJson(c,tx,AnalyticsSql,actor.AccountId,new(1,20,"","","","",null,null,"received"),ct);await tx.CommitAsync(ct);
        return await TroveAnalyticsEndpoints.ForwardAsync(clients,config,"/v1/account/analysis",JsonSerializer.Deserialize<JsonElement>(json!),ct);
    }
}
