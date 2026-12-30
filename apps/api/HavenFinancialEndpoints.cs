using System.Security.Claims;
using System.Text.Json;
using Npgsql;
using NpgsqlTypes;
namespace Conflumix.Api;

public sealed record HavenFinancialInput(Guid NeedId,string Mechanism="direct_money",decimal Amount=0,decimal Percentage=0,Guid? SourceId=null,Guid? ClientRequestId=null,string? ConsentDigest=null,string? Workspace=null);
public static partial class HavenContributionEndpoints
{
 internal sealed record MoneyQuote(Need Need,long Amount,long? Basis,decimal? Percentage,string? Policy,string BasisDefinition,object Summary,string Digest);
 internal static async Task<MoneyQuote?> QuoteMoney(NpgsqlConnection c,NpgsqlTransaction tx,HavenFinancialInput input,Guid actor,CancellationToken ct){
  if(!HavenWorkspaceScope.Valid(input.Workspace)||input.Workspace is "organization" or "community")return null;
  var allowed=input.Workspace switch{"trove"=>"trove_seller","reuse"=>"reuse_seller","forge_publisher" or "forge_solver"=>input.Workspace,_=>""};
  if(input.Workspace is not null && input.Mechanism!="direct_money" && input.Mechanism!=allowed)return null;
  if(input.Mechanism.StartsWith("forge_",StringComparison.Ordinal)&&input.Workspace!=input.Mechanism)return null;
  if(ForgeScope(input.Workspace)&&!await ForgeAccess(c,tx,actor,input.Workspace!,ct))return null;
  var need=await ReadNeed(c,tx,input.NeedId,ct);if(need is null||need.Recipient==actor)return null;
  if(input.Workspace=="trove"&&input.Mechanism=="direct_money"){await using var match=new NpgsqlCommand("SELECT EXISTS(SELECT 1 FROM app.haven_listing_opportunity WHERE need_id=@need AND seller_user_id=@actor AND mode='trove' AND active AND eligibility='eligible' AND decision<>'declined' AND evaluated_at>now()-interval '2 minutes')",c,tx);match.Parameters.AddWithValue("need",input.NeedId);match.Parameters.AddWithValue("actor",actor);if(await match.ExecuteScalarAsync(ct) is not true)return null;}
  long amount;long? basis=null;decimal? percentage=null;string? policy=null;string definition;
  if(input.Mechanism=="direct_money"){
   if(input.SourceId.HasValue||input.Percentage!=0||!HavenContributionPolicy.ValidMoney(input.Amount))return null;amount=HavenContributionPolicy.Minor(input.Amount);definition="Explicit independent monetary contribution; does not fulfill physical quantity.";
  }else{
   if(input.Amount!=0||input.SourceId is null)return null;
   await using(var q=new NpgsqlCommand("SELECT minimum_percent,recommended_percent,maximum_percent,policy_version FROM app.haven_contribution_rate WHERE mechanism=@mode",c,tx)){
    q.Parameters.AddWithValue("mode",input.Mechanism);await using var r=await q.ExecuteReaderAsync(ct);if(!await r.ReadAsync(ct)||!HavenContributionPolicy.ValidPercentage(new(r.GetDecimal(0),r.GetDecimal(1),r.GetDecimal(2)),input.Percentage))return null;policy=r.GetString(3);
   }
   await using(var q=new NpgsqlCommand("SELECT app.haven_contribution_basis(@mode,@source,@actor)",c,tx)){q.Parameters.AddWithValue("mode",input.Mechanism);q.Parameters.AddWithValue("source",input.SourceId.Value);q.Parameters.AddWithValue("actor",actor);if(await q.ExecuteScalarAsync(ct) is not long value)return null;basis=value;}
   percentage=input.Percentage;amount=decimal.ToInt64(decimal.Round(basis.Value*input.Percentage/100,0,MidpointRounding.AwayFromZero));
   definition=input.Mechanism.StartsWith("forge_")?"Final agreed compensation on a completed assignment. Independent voluntary payment, not a deduction or evidence of solver payout.":"Completed merchandise amount after discount, excluding delivery. Independent proposed payment, not evidence of seller income or a deduction from sale proceeds.";
  }
  JsonElement? task=null;if(ForgeScope(input.Mechanism)){var activity=await ForgeActivities(c,tx,actor,input.Mechanism,input.SourceId,ct);if(activity.Count!=1)return null;task=activity[0];}
  var summary=new{task,contributorRole=ForgeScope(input.Workspace)?input.Workspace![6..]:null,publisherCommitmentMinor=input.Mechanism=="forge_publisher"?basis+amount:null,contributionTotalMinor=amount,chargesMinor=(long?)null,workspace=input.Workspace??"donor",input.Mechanism,needId=need.Id,needTitle=need.Data.GetProperty("title").GetString(),recipientOrganizationId=need.Organization,recipientOrganization=need.OrganizationName,contributorId=actor,input.SourceId,basisMinor=basis,percentage,policyVersion=policy,amountMinor=amount,currency="PKR",basisDefinition=definition,terms="Separate voluntary Safepay Sandbox payment. Confirmation is not real-money disbursement, physical receipt or need fulfillment. Zero contribution remains optional."};
  return new(need,amount,basis,percentage,policy,definition,summary,Digest(summary));
 }
 static async Task<IResult> FinancialOptions(string? workspace,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct){
  if(!HavenWorkspaceScope.Valid(workspace))return Results.BadRequest(new{error="Invalid contribution workspace."});
  var a=await ContributionActor(user,profiles,ct);if(a is null)return Results.Unauthorized();if(db.DataSource is null)return Unavailable();await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);if(!await Ready(c,ct))return Unavailable();await using var tx=await c.BeginTransactionAsync(ct);await Context(c,tx,a.AccountId,ct);
  var mechanism=workspace switch{null=>"","trove"=>"trove_seller","reuse"=>"reuse_seller","forge_publisher" or "forge_solver"=>workspace,_=>"__none__"};
  var rates=new List<object>();await using(var q=new NpgsqlCommand("SELECT mechanism,minimum_percent,recommended_percent,maximum_percent,policy_version FROM app.haven_contribution_rate WHERE (@mechanism='' OR mechanism=@mechanism) ORDER BY mechanism",c,tx)){q.Parameters.AddWithValue("mechanism",mechanism);await using var r=await q.ExecuteReaderAsync(ct);while(await r.ReadAsync(ct))rates.Add(new{mechanism=r.GetString(0),minimum=r.GetDecimal(1),recommended=r.GetDecimal(2),maximum=r.GetDecimal(3),version=r.GetString(4)});}
  var sources=new List<JsonElement>();await using(var q=new NpgsqlCommand("""
   SELECT jsonb_build_object('id',x.id,'mechanism',x.mechanism,'label',x.label,'basisMinor',app.haven_contribution_basis(x.mechanism,x.id,@actor))::text
   FROM (
    SELECT o.id,'trove_seller'::text mechanism,o.reference label FROM app.sales_order o JOIN app.seller_profile s ON s.id=o.seller_profile_id WHERE s.user_id=@actor AND o.status='completed'
    UNION ALL SELECT id,'reuse_seller',reference FROM app.reuse_transaction WHERE seller_user_id=@actor AND status='completed'
    UNION ALL SELECT id,'forge_publisher','Completed FORGE assignment' FROM app.task_assignment WHERE owner_user_id=@actor AND status='completed'
    UNION ALL SELECT id,'forge_solver','Completed FORGE assignment' FROM app.task_assignment WHERE solver_user_id=@actor AND status='completed'
   )x WHERE (@mechanism='' OR x.mechanism=@mechanism) AND app.haven_contribution_basis(x.mechanism,x.id,@actor) IS NOT NULL ORDER BY x.mechanism,x.id LIMIT 1000
   """,c,tx)){q.Parameters.AddWithValue("actor",a.AccountId);q.Parameters.AddWithValue("mechanism",mechanism);await using var r=await q.ExecuteReaderAsync(ct);while(await r.ReadAsync(ct))sources.Add(JsonSerializer.Deserialize<JsonElement>(r.GetString(0)));}
  return Results.Ok(new{rates,sources});
 }
 static IResult MoneyChanged()=>Results.Conflict(new{error="The need, eligible activity or financial summary changed. Review current details and explicitly confirm again."});
 static async Task<IResult> PreviewMoney(HavenFinancialInput input,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct){
  var a=await ContributionActor(user,profiles,ct);if(a is null)return Results.Unauthorized();if(db.DataSource is null)return Unavailable();await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);if(!await Ready(c,ct))return Unavailable();await using var tx=await c.BeginTransactionAsync(ct);await Context(c,tx,a.AccountId,ct);var quote=await QuoteMoney(c,tx,input,a.AccountId,ct);return quote is null?MoneyChanged():Results.Ok(new{summary=quote.Summary,consentDigest=quote.Digest,canConfirm=quote.Amount>0});
 }
 static async Task<IResult> ConfirmMoney(HavenFinancialInput input,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct){
  var a=await ContributionActor(user,profiles,ct);if(a is null)return Results.Unauthorized();if(db.DataSource is null)return Unavailable();if(input.ClientRequestId is null||input.ClientRequestId==Guid.Empty||input.ConsentDigest is null)return Results.BadRequest();await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);if(!await Ready(c,ct))return Unavailable();await using var tx=await c.BeginTransactionAsync(ct);await Context(c,tx,a.AccountId,ct);
  await using(var gate=new NpgsqlCommand("SELECT id FROM app.app_user WHERE id=@actor FOR UPDATE",c,tx)){gate.Parameters.AddWithValue("actor",a.AccountId);await gate.ExecuteScalarAsync(ct);}
  await using(var prior=new NpgsqlCommand("SELECT id,consent_digest FROM app.haven_financial_contribution WHERE contributor_user_id=@actor AND client_request_id=@key",c,tx)){prior.Parameters.AddWithValue("actor",a.AccountId);prior.Parameters.AddWithValue("key",input.ClientRequestId.Value);await using var r=await prior.ExecuteReaderAsync(ct);if(await r.ReadAsync(ct))return r.GetString(1)==input.ConsentDigest?Results.Ok(new{id=r.GetGuid(0),replayed=true}):Changed();}
  var quote=await QuoteMoney(c,tx,input,a.AccountId,ct);if(quote is null||quote.Amount<=0||quote.Digest!=input.ConsentDigest)return MoneyChanged();var id=Guid.NewGuid();
  try{await using var q=new NpgsqlCommand("""
   INSERT INTO app.haven_financial_contribution(id,contributor_user_id,recipient_user_id,organization_id,need_id,mechanism,source_id,policy_version,basis_minor,percentage,basis_definition,amount_minor,consent_digest,consent_snapshot,client_request_id)
   VALUES(@id,@actor,@recipient,@org,@need,@mode,@source,@policy,@basis,@percentage,@definition,@amount,@digest,@snapshot,@key)
   """,c,tx);q.Parameters.AddWithValue("id",id);q.Parameters.AddWithValue("actor",a.AccountId);q.Parameters.AddWithValue("recipient",quote.Need.Recipient);q.Parameters.AddWithValue("org",quote.Need.Organization);q.Parameters.AddWithValue("need",input.NeedId);q.Parameters.AddWithValue("mode",input.Mechanism);Id(q,"source",input.SourceId);q.Parameters.Add("policy",NpgsqlDbType.Text).Value=(object?)quote.Policy??DBNull.Value;q.Parameters.Add("basis",NpgsqlDbType.Bigint).Value=(object?)quote.Basis??DBNull.Value;q.Parameters.Add("percentage",NpgsqlDbType.Numeric).Value=(object?)quote.Percentage??DBNull.Value;q.Parameters.AddWithValue("definition",quote.BasisDefinition);q.Parameters.AddWithValue("amount",quote.Amount);q.Parameters.AddWithValue("digest",quote.Digest);q.Parameters.AddWithValue("snapshot",NpgsqlDbType.Jsonb,JsonSerializer.Serialize(quote.Summary,Json));q.Parameters.AddWithValue("key",input.ClientRequestId.Value);await q.ExecuteNonQueryAsync(ct);await tx.CommitAsync(ct);return Results.Created($"/api/haven/contributions/financial/{id}",new{id,state="intent"});}catch(PostgresException ex)when(ex.SqlState is "23505" or "23514" or "42501"){return MoneyChanged();}
 }
 static async Task<IResult> ListMoney(string? workspace,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,HttpContext http,CancellationToken ct){
  if(!HavenWorkspaceScope.Valid(workspace))return Results.BadRequest(new{error="Invalid contribution workspace."});
  var a=await ContributionActor(user,profiles,ct);if(a is null)return Results.Unauthorized();if(db.DataSource is null)return Unavailable();http.Response.Headers.CacheControl="private,no-store";await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);if(!await Ready(c,ct))return Unavailable();await using var tx=await c.BeginTransactionAsync(ct);await Context(c,tx,a.AccountId,ct);var items=new List<JsonElement>();await using var q=new NpgsqlCommand("SELECT ("+FinancialProjection+")::text FROM app.haven_financial_contribution f WHERE "+HavenWorkspaceScope.Money(workspace)+" ORDER BY created_at DESC,id DESC LIMIT 1001",c,tx);q.Parameters.AddWithValue("actor",a.AccountId);if(!HavenWorkspaceScope.ApplyFilters(q,http,"f.state","f.source_id","f.mechanism"))return Results.BadRequest(new{error="Invalid contribution filters."});await using var r=await q.ExecuteReaderAsync(ct);while(await r.ReadAsync(ct))items.Add(JsonSerializer.Deserialize<JsonElement>(r.GetString(0)));return items.Count>1000?Unavailable():Results.Ok(new{actorId=a.AccountId,items});
 }
}
