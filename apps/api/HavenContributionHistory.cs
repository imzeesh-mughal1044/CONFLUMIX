using System.Security.Claims;
using System.Text.Json;
using Npgsql;
namespace Conflumix.Api;
public static partial class HavenContributionEndpoints{
 static async Task<IResult> ReadMoney(Guid id,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,HttpContext http,CancellationToken ct){
  var a=await ContributionActor(user,profiles,ct);if(a is null)return Results.Unauthorized();if(db.DataSource is null)return Unavailable();http.Response.Headers.CacheControl="private,no-store";await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);if(!await Ready(c,ct))return Unavailable();await using var tx=await c.BeginTransactionAsync(ct);await Context(c,tx,a.AccountId,ct);
  await using var q=new NpgsqlCommand("""
   SELECT jsonb_build_object('contribution',/*financial_projection*/,'history',coalesce((SELECT jsonb_agg(jsonb_build_object('toStatus',x.state,'at',x.started_at,'verifiedAt',x.verified_at,'failureCode',x.failure_code) ORDER BY x.started_at,x.id) FROM app.payment_attempt x WHERE x.haven_contribution_id=f.id),'[]'::jsonb))::text
   FROM app.haven_financial_contribution f WHERE id=@id AND (contributor_user_id=@actor OR recipient_user_id=@actor)
   """.Replace("/*financial_projection*/",FinancialProjection),c,tx);q.Parameters.AddWithValue("id",id);q.Parameters.AddWithValue("actor",a.AccountId);if(await q.ExecuteScalarAsync(ct) is not string data)return Results.NotFound();var record=JsonSerializer.Deserialize<JsonElement>(data);var contribution=record.GetProperty("contribution");var mechanism=contribution.GetProperty("mechanism").GetString()!;var snapshot=contribution.GetProperty("consent_snapshot");var workspace=snapshot.TryGetProperty("workspace",out var scope)?scope.GetString():null;return Results.Ok(new{returnPath=HavenWorkspaceScope.FinancialHome(mechanism,workspace,contribution.GetProperty("contributor_user_id").GetGuid()==a.AccountId),contribution,history=record.GetProperty("history")});
 }
 static async Task<IResult> ReadSponsorship(Guid id,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,HttpContext http,CancellationToken ct){
  var a=await ContributionActor(user,profiles,ct);if(a is null)return Results.Unauthorized();if(db.DataSource is null)return Unavailable();http.Response.Headers.CacheControl="private,no-store";await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);if(!await SponsorReady(c,ct))return Unavailable();await using var tx=await c.BeginTransactionAsync(ct);await Context(c,tx,a.AccountId,ct);
  await using var q=new NpgsqlCommand("""
   SELECT jsonb_build_object('sponsorship',to_jsonb(s)-'delivery_snapshot'-'request_digest'-'client_request_id','history',coalesce((SELECT jsonb_agg(jsonb_build_object('fromStatus',e.from_state,'toStatus',e.to_state,'at',e.occurred_at,'source',e.source) ORDER BY e.occurred_at,e.id) FROM app.haven_sponsorship_event e WHERE e.sponsorship_id=s.id),'[]'::jsonb))::text
   FROM app.haven_sponsorship s WHERE id=@id AND (sponsor_user_id=@actor OR recipient_user_id=@actor)
   """,c,tx);q.Parameters.AddWithValue("id",id);q.Parameters.AddWithValue("actor",a.AccountId);return await q.ExecuteScalarAsync(ct) is string data?Results.Ok(JsonSerializer.Deserialize<JsonElement>(data)):Results.NotFound();
 }
 const string ContributionAnalyticsSql="""
 SELECT value::text FROM (
  SELECT 'financial:'||f.id id,jsonb_build_object('id','financial:'||f.id,'mechanism',f.mechanism,'amountMinor',f.amount_minor,'percentage',CASE WHEN f.contributor_user_id=@actor OR f.mechanism NOT IN ('forge_publisher','forge_solver') THEN f.percentage END,'paymentState',f.state,'createdAt',f.created_at) value
   FROM app.haven_financial_contribution f WHERE contributor_user_id=@actor OR recipient_user_id=@actor
  UNION ALL SELECT 'physical:'||c.id,jsonb_build_object('id','physical:'||c.id,'mechanism','physical_donation','paymentState','not_applicable','createdAt',c.created_at)
   FROM app.donation_claim c WHERE source_owner_user_id=@actor OR claimant_user_id=@actor OR created_by_user_id=@actor
  UNION ALL SELECT 'sponsorship:'||s.id,jsonb_build_object('id','sponsorship:'||s.id,'mechanism','sponsored_purchase','amountMinor',coalesce(o.total,t.total)*100,'paymentState',s.state,'createdAt',s.created_at)
   FROM app.haven_sponsorship s LEFT JOIN app.sales_order o ON o.id=s.order_id LEFT JOIN app.reuse_transaction t ON t.id=s.reuse_transaction_id
   WHERE sponsor_user_id=@actor OR recipient_user_id=@actor
 ) observations ORDER BY id LIMIT 10001
 """;
 static string ScopedContributionAnalytics(string? workspace)=>ContributionAnalyticsSql
  .Replace("contributor_user_id=@actor OR recipient_user_id=@actor",HavenWorkspaceScope.Money(workspace))
  .Replace("source_owner_user_id=@actor OR claimant_user_id=@actor OR created_by_user_id=@actor",HavenWorkspaceScope.Claims(workspace))
  .Replace("sponsor_user_id=@actor OR recipient_user_id=@actor",HavenWorkspaceScope.Sponsors(workspace));
 static async Task<IResult> ReadClaim(Guid id,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,HttpContext http,CancellationToken ct){
  var a=await ContributionActor(user,profiles,ct);if(a is null)return Results.Unauthorized();if(db.DataSource is null)return Unavailable();http.Response.Headers.CacheControl="private,no-store";await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);if(!await Ready(c,ct))return Unavailable();await using var tx=await c.BeginTransactionAsync(ct);await Context(c,tx,a.AccountId,ct);
  JsonElement claim;await using(var q=new NpgsqlCommand("SELECT ("+ClaimProjection+")::text FROM app.donation_claim c WHERE c.id=@id AND (c.source_owner_user_id=@actor OR c.claimant_user_id=@actor OR c.created_by_user_id=@actor)",c,tx)){q.Parameters.AddWithValue("id",id);q.Parameters.AddWithValue("actor",a.AccountId);if(await q.ExecuteScalarAsync(ct) is not string data)return Results.NotFound();claim=JsonSerializer.Deserialize<JsonElement>(data);}
  var history=new List<JsonElement>();await using(var q=new NpgsqlCommand("SELECT jsonb_build_object('fromStatus',from_status,'toStatus',to_status,'at',occurred_at,'detail',detail)::text FROM app.donation_claim_event WHERE claim_id=@id ORDER BY occurred_at,id LIMIT 1000",c,tx)){q.Parameters.AddWithValue("id",id);await using var r=await q.ExecuteReaderAsync(ct);while(await r.ReadAsync(ct))history.Add(JsonSerializer.Deserialize<JsonElement>(r.GetString(0)));}return Results.Ok(new{claim,history});
 }
 static async Task<IResult> CancelMoneyIntent(Guid id,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct){
  var a=await ContributionActor(user,profiles,ct);if(a is null)return Results.Unauthorized();if(db.DataSource is null)return Unavailable();await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);if(!await Ready(c,ct))return Unavailable();await using var tx=await c.BeginTransactionAsync(ct);await Context(c,tx,a.AccountId,ct);await using var q=new NpgsqlCommand("UPDATE app.haven_financial_contribution SET state='cancelled',updated_at=now() WHERE id=@id AND contributor_user_id=@actor AND state='intent' AND NOT EXISTS(SELECT 1 FROM app.payment p WHERE p.haven_contribution_id=app.haven_financial_contribution.id)",c,tx);q.Parameters.AddWithValue("id",id);q.Parameters.AddWithValue("actor",a.AccountId);if(await q.ExecuteNonQueryAsync(ct)!=1)return Changed();await tx.CommitAsync(ct);return Results.Ok(new{id,state="cancelled"});
 }
 static async Task<IResult> CancelSponsorship(Guid id,HavenClaimDecision input,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct){
  var a=await ContributionActor(user,profiles,ct);if(a is null)return Results.Unauthorized();if(db.DataSource is null)return Unavailable();await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);if(!await SponsorReady(c,ct))return Unavailable();await using var tx=await c.BeginTransactionAsync(ct);await Context(c,tx,a.AccountId,ct);await using var q=new NpgsqlCommand("UPDATE app.haven_sponsorship SET state='cancelled',version=version+1,updated_at=now() WHERE id=@id AND version=@version AND state IN ('requested','approved') AND (sponsor_user_id=@actor OR recipient_user_id=@actor AND state='requested') RETURNING sponsor_user_id,recipient_user_id",c,tx);q.Parameters.AddWithValue("id",id);q.Parameters.AddWithValue("version",input.Version);q.Parameters.AddWithValue("actor",a.AccountId);Guid sponsor,recipient;await using(var r=await q.ExecuteReaderAsync(ct)){if(!await r.ReadAsync(ct))return Changed();sponsor=r.GetGuid(0);recipient=r.GetGuid(1);}await NotificationEndpoints.Add(c,tx,a.AccountId==sponsor?recipient:sponsor,"haven","haven_claim_rejected","Sponsorship request cancelled","No commercial order or payment was created for this request.","haven_sponsorship",id,"/account/donations/contributions",$"haven:sponsor:{id}:cancelled",ct);await tx.CommitAsync(ct);return Results.Ok(new{id,state="cancelled"});
 }
}
