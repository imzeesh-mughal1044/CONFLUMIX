using System.Security.Claims;
using System.Text.Json;
using Npgsql;
namespace Conflumix.Api;

public static partial class HavenContributionEndpoints
{
 public static void MapHavenForgeEndpoints(this IEndpointRouteBuilder app){
  var group=app.MapGroup("/api/haven/forge/{role}").RequireAuthorization().RequireRateLimiting("seller");
  group.MapGet("/activity",ForgeActivity);group.MapGet("/analytics",ForgeAnalytics);
 }
 internal static bool ForgeScope(string? scope)=>scope is "forge_publisher" or "forge_solver";
 internal static async Task<bool> ForgeAccess(NpgsqlConnection c,NpgsqlTransaction? tx,Guid actor,string scope,CancellationToken ct){
  if(!ForgeScope(scope))return false;
  // Retain historical participant access even if a later profile/photo edit makes onboarding incomplete.
  await using var q=new NpgsqlCommand(scope=="forge_publisher"
   ?"SELECT EXISTS(SELECT 1 FROM app.task t JOIN app.task_assignment a ON a.task_id=t.id WHERE t.owner_user_id=@actor AND a.owner_user_id=@actor)"
   :"SELECT EXISTS(SELECT 1 FROM app.task_proposal p JOIN app.task_assignment a ON a.proposal_id=p.id WHERE p.solver_user_id=@actor AND a.solver_user_id=@actor)",c,tx);q.Parameters.AddWithValue("actor",actor);
  return await q.ExecuteScalarAsync(ct) is true||await ForgeProfileEndpoints.Complete(c,tx,actor,scope[6..],ct);
 }
 const string ForgeActivitySql="""
 SELECT jsonb_build_object('id',a.id,'taskId',t.id,'title',t.title,
  'basisMinor',app.haven_contribution_basis(@scope,a.id,@actor),'completedAt',a.ended_at,
  'paymentState',(SELECT p.state FROM app.payment p WHERE p.forge_assignment_id=a.id ORDER BY p.created_at DESC LIMIT 1),
  'workroomPath','/dashboard/tasks/work/'||t.id||'#payment')::text
 FROM app.task_assignment a JOIN app.task t ON t.id=a.task_id JOIN app.task_proposal p ON p.id=a.proposal_id
 WHERE (@selected::uuid IS NULL OR a.id=@selected) AND (@scope='forge_publisher' AND t.owner_user_id=@actor AND a.owner_user_id=@actor OR @scope='forge_solver' AND p.solver_user_id=@actor AND a.solver_user_id=@actor) AND app.haven_contribution_basis(@scope,a.id,@actor) IS NOT NULL
 ORDER BY a.ended_at DESC,a.id LIMIT 1001
 """;
 internal static async Task<List<JsonElement>> ForgeActivities(NpgsqlConnection c,NpgsqlTransaction tx,Guid actor,string scope,Guid? selected,CancellationToken ct){
  var rows=new List<JsonElement>();await using var q=new NpgsqlCommand(ForgeActivitySql,c,tx);q.Parameters.AddWithValue("scope",scope);q.Parameters.AddWithValue("actor",actor);Id(q,"selected",selected);await using var r=await q.ExecuteReaderAsync(ct);while(await r.ReadAsync(ct))rows.Add(JsonSerializer.Deserialize<JsonElement>(r.GetString(0)));return rows;
 }
 static async Task<IResult> ForgeActivity(string role,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,HttpContext http,CancellationToken ct)=>await ForgeRead(role,false,user,profiles,db,http,ct);
 static async Task<IResult> ForgeAnalytics(string role,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,HttpContext http,CancellationToken ct)=>await ForgeRead(role,true,user,profiles,db,http,ct);
 static async Task<IResult> ForgeRead(string role,bool analytics,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,HttpContext http,CancellationToken ct){
  if(role is not("publisher" or "solver"))return Results.NotFound();var scope="forge_"+role;
  var actor=await ContributionActor(user,profiles,ct);if(actor is null)return Results.Unauthorized();if(db.DataSource is null)return Unavailable();http.Response.Headers.CacheControl="private,no-store";
  List<JsonElement> activity,money;
  {
  await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);if(!await Ready(c,ct))return Unavailable();await using var tx=await c.BeginTransactionAsync(ct);await Context(c,tx,actor.AccountId,ct);if(!await ForgeAccess(c,tx,actor.AccountId,scope,ct))return Results.Forbid();
  activity=await ForgeActivities(c,tx,actor.AccountId,scope,null,ct);if(activity.Count>1000)return Unavailable();
  money=new List<JsonElement>();await using(var q=new NpgsqlCommand("SELECT ("+FinancialProjection+")::text FROM app.haven_financial_contribution f WHERE "+HavenWorkspaceScope.Money(scope)+" ORDER BY created_at DESC,id DESC LIMIT 1001",c,tx)){q.Parameters.AddWithValue("actor",actor.AccountId);await using var r=await q.ExecuteReaderAsync(ct);while(await r.ReadAsync(ct))money.Add(JsonSerializer.Deserialize<JsonElement>(r.GetString(0)));}if(money.Count>1000)return Unavailable();
  if(!analytics){JsonElement rate;await using var q=new NpgsqlCommand("SELECT jsonb_build_object('minimum',minimum_percent,'recommended',recommended_percent,'maximum',maximum_percent,'version',policy_version)::text FROM app.haven_contribution_rate WHERE mechanism=@scope",c,tx);q.Parameters.AddWithValue("scope",scope);if(await q.ExecuteScalarAsync(ct) is not string value)return Unavailable();rate=JsonSerializer.Deserialize<JsonElement>(value);return Results.Ok(new{actorId=actor.AccountId,role,activity,contributions=money,rate,limit=1000});}
  }
  var config=http.RequestServices.GetRequiredService<IConfiguration>();if(!Uri.TryCreate(config["Analytics:BaseUrl"],UriKind.Absolute,out var uri))return Unavailable();var clients=http.RequestServices.GetRequiredService<IHttpClientFactory>();using var client=clients.CreateClient(ProductionDeployment.AnalyticsClient);client.Timeout=TimeSpan.FromSeconds(12);
  try{using var response=await client.PostAsJsonAsync(new Uri(uri,"/v1/haven/forge-analysis"),new{role,activity,contributions=money},ct);return response.IsSuccessStatusCode?Results.Ok(await response.Content.ReadFromJsonAsync<JsonElement>(ct)):Unavailable();}catch(Exception e)when(e is HttpRequestException or JsonException||e is TaskCanceledException&&!ct.IsCancellationRequested){return Unavailable();}
 }
 // Recipient views retain necessary contribution facts, never private task/assignment/compensation snapshots.
 internal const string FinancialProjection="""
 (CASE WHEN f.contributor_user_id=@actor OR NOT(f.mechanism IN ('forge_publisher','forge_solver') OR coalesce(f.consent_snapshot->>'workspace','') IN ('forge_publisher','forge_solver'))
 THEN to_jsonb(f)-'consent_digest'-'client_request_id'
 ELSE (to_jsonb(f)-'consent_digest'-'client_request_id'-'source_id'-'basis_minor'-'percentage'-'basis_definition') || jsonb_build_object(
  'source_id',NULL,'basis_minor',NULL,'percentage',NULL,'basis_definition','Independent FORGE contribution; no task compensation or payout disclosed.',
  'consent_snapshot',jsonb_build_object('workspace',f.consent_snapshot->>'workspace','mechanism',f.mechanism,'needTitle',f.consent_snapshot->>'needTitle','recipientOrganization',f.consent_snapshot->>'recipientOrganization','contributorRole',coalesce(f.consent_snapshot->>'contributorRole',replace(CASE WHEN f.mechanism IN ('forge_publisher','forge_solver') THEN f.mechanism ELSE f.consent_snapshot->>'workspace' END,'forge_','')),'basisDefinition','Independent FORGE contribution; task details remain private.')) END) || jsonb_build_object('confirmed_at',CASE WHEN f.state='sandbox_confirmed' THEN coalesce((SELECT min(pa.verified_at) FROM app.payment_attempt pa WHERE pa.haven_contribution_id=f.id AND pa.state='confirmed'),f.updated_at) ELSE NULL END)
 """;
}
