using Microsoft.AspNetCore.Http;
using Npgsql;
namespace Conflumix.Api;
internal static class HavenScopedContributionFilter {
 internal static RouteGroupBuilder WithHavenScope(this RouteGroupBuilder group,bool trove=false,string? forced=null){
  return group.AddEndpointFilterFactory((factory,next)=>async invocation=>{
   var http=invocation.HttpContext;var requested=http.Request.Query["workspace"].ToString();var fixedScope=trove?"trove":forced;var scope=fixedScope??(requested.Length==0?null:requested);
   if(!HavenWorkspaceScope.Valid(scope)||fixedScope is not null&&requested.Length>0&&requested!=fixedScope)return Results.BadRequest(new{error="Invalid contribution workspace."});
   if(scope is null)return await next(invocation);
   if(HavenContributionEndpoints.ForgeScope(scope)){
    var fp=http.RequestServices.GetRequiredService<ProfileStore>();var fa=await fp.EnsureAsync(http.User,http.RequestAborted);if(fa is not{Status:"active"})return Results.Unauthorized();var fd=http.RequestServices.GetRequiredService<ConflumixDatabase>();if(fd.DataSource is null)return Results.StatusCode(503);await using var fc=await fd.DataSource.OpenObservedConnectionAsync(http.RequestAborted);await using var ft=await fc.BeginTransactionAsync(http.RequestAborted);await HavenOrganizationEndpoints.Actor(fc,ft,fa.AccountId,http.RequestAborted);if(!await HavenContributionEndpoints.ForgeAccess(fc,ft,fa.AccountId,scope!,http.RequestAborted))return Results.Forbid();
    foreach(var value in invocation.Arguments){if(value is HavenPhysicalInput or HavenSponsorInput)return Results.BadRequest(new{error="FORGE contributions are independent monetary support."});if(value is HavenFinancialInput fm&&(fm.Workspace!=scope||fm.Mechanism!="direct_money"&&fm.Mechanism!=scope))return Results.BadRequest(new{error="FORGE contributor role does not match the financial context."});}
   }
   var parameters=factory.MethodInfo.GetParameters();for(var i=0;i<parameters.Length;i++)if(parameters[i].Name=="workspace")invocation.Arguments[i]=scope;
   http.Items["haven.workspace"]=scope;
   foreach(var value in invocation.Arguments){
    if(value is HavenPhysicalInput physical && (scope=="trove" && (physical.SourceMode!="trove"||physical.Direction!="donor_offer"||physical.OpportunityId is null||physical.Fingerprint?.Length!=64)))return Results.BadRequest(new{error="Select a current owned TROVE matching opportunity."});
    if(value is HavenFinancialInput money && scope=="trove" && (money.Workspace!="trove"||money.Mechanism is not("direct_money" or "trove_seller")))return Results.BadRequest(new{error="TROVE financial context is required."});
    if(value is HavenFinancialInput relayMoney && (scope=="community" || scope=="reuse"&&(relayMoney.Workspace!="reuse"||relayMoney.Mechanism is not("direct_money" or "reuse_seller"))))return Results.BadRequest(new{error="Financial mechanism does not belong to this RELAY workspace."});
    if(value is HavenSponsorInput && scope is "trove" or "reuse" or "community")return Results.BadRequest(new{error="TROVE sellers enable participation from their own matching opportunity. Sponsors request purchases through the public HAVEN contribution workflow."});
   }
   if(scope is "reuse" or "community" && invocation.Arguments.OfType<HavenPhysicalInput>().FirstOrDefault() is {} relay){
    if(relay.SourceMode!="reuse"||relay.Direction!="donor_offer"||relay.OpportunityId is null||relay.Fingerprint?.Length!=64||!relay.OwnershipConfirmed||!relay.ConditionConfirmed)return Results.BadRequest(new{error="Select an owned current RELAY opportunity and confirm ownership and condition."});
    var relayDb=http.RequestServices.GetRequiredService<ConflumixDatabase>();var relayProfiles=http.RequestServices.GetRequiredService<ProfileStore>();var relayActor=await relayProfiles.EnsureAsync(http.User,http.RequestAborted);if(relayActor is not{Status:"active"})return Results.Unauthorized();if(relayDb.DataSource is null)return Results.StatusCode(503);await using var rc=await relayDb.DataSource.OpenObservedConnectionAsync(http.RequestAborted);await using var rt=await rc.BeginTransactionAsync(http.RequestAborted);await HavenOrganizationEndpoints.Actor(rc,rt,relayActor.AccountId,http.RequestAborted);await using var rq=new NpgsqlCommand("SELECT EXISTS(SELECT 1 FROM app.reuse_listing l LEFT JOIN app.seller_profile s ON s.id=l.seller_profile_id WHERE l.id=@id AND coalesce(l.owner_user_id,s.user_id)=@actor AND "+(scope=="community"?"l.owner_user_id=@actor":"l.owner_user_id IS NULL")+")",rc,rt);rq.Parameters.AddWithValue("id",relay.SourceId);rq.Parameters.AddWithValue("actor",relayActor.AccountId);if(await rq.ExecuteScalarAsync(http.RequestAborted) is not true)return Results.NotFound();
   }
   if(!http.Request.RouteValues.TryGetValue("id",out var raw)||!Guid.TryParse(raw?.ToString(),out var id))return await next(invocation);
   var db=http.RequestServices.GetRequiredService<ConflumixDatabase>();var profiles=http.RequestServices.GetRequiredService<ProfileStore>();var actor=await profiles.EnsureAsync(http.User,http.RequestAborted);if(actor is not{Status:"active"})return Results.Unauthorized();if(db.DataSource is null)return Results.StatusCode(503);
   var path=http.Request.Path.Value??"";var (table,alias,predicate)=path.Contains("/claims/")?("app.donation_claim","c",HavenWorkspaceScope.Claims(scope)):path.Contains("/financial/")?("app.haven_financial_contribution","f",HavenWorkspaceScope.Money(scope)):path.Contains("/sponsorships/")?("app.haven_sponsorship","s",HavenWorkspaceScope.Sponsors(scope)):("","","");
   if(table.Length==0)return await next(invocation);
   await using(var c=await db.DataSource.OpenObservedConnectionAsync(http.RequestAborted)){await using var tx=await c.BeginTransactionAsync(http.RequestAborted);await HavenOrganizationEndpoints.Actor(c,tx,actor.AccountId,http.RequestAborted);await using var q=new NpgsqlCommand($"SELECT EXISTS(SELECT 1 FROM {table} {alias} WHERE {alias}.id=@id AND ({predicate}))",c,tx);q.Parameters.AddWithValue("id",id);q.Parameters.AddWithValue("actor",actor.AccountId);if(await q.ExecuteScalarAsync(http.RequestAborted) is not true)return Results.NotFound();}
   return await next(invocation);
  });
 }
}
