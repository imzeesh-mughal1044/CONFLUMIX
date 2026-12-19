using System.Reflection;
using System.Text.Json;
using Conflumix.Api;
using Microsoft.Extensions.Configuration;
using Npgsql;
var cfg=new ConfigurationBuilder().AddUserSecrets("358379f0-303c-4c1f-93b2-43f9d9d8cb9e").Build();
var cs=new NpgsqlConnectionStringBuilder(cfg.GetConnectionString("Conflumix")){Port=6543,Pooling=false,MaxAutoPrepare=0};
await using var c=new NpgsqlConnection(cs.ConnectionString);await c.OpenAsync();
var asm=typeof(HavenContributionPolicy).Assembly;var flags=BindingFlags.Static|BindingFlags.NonPublic;
var projection=(string)typeof(HavenContributionEndpoints).GetField("FinancialProjection",flags)!.GetRawConstantValue()!;
var entries=JsonSerializer.Deserialize<JsonElement[]>(File.ReadAllText(".tmp/forge-haven/technical-intents.json"))!;
var keys=entries.Select(e=>e.GetProperty("ClientRequestId").GetGuid()).Distinct().ToArray();var checks=0;
void Check(bool ok,string label){if(!ok)throw new Exception(label);checks++;Console.WriteLine("PASS "+label);}
var recipient=Guid.Parse("0826982b-b2b0-4bd1-a6ef-1ef16022ca6a");
var ids=new List<Guid>();
await using(var tx=await c.BeginTransactionAsync()){
 await using(var context=new NpgsqlCommand("SET TRANSACTION READ ONLY; SELECT set_config('app.haven_actor',@actor,true)",c,tx)){context.Parameters.AddWithValue("actor",recipient.ToString());await context.ExecuteNonQueryAsync();}
 await using(var q=new NpgsqlCommand("SELECT ("+projection+")::text FROM app.haven_financial_contribution f WHERE f.client_request_id=ANY(@keys) AND f.recipient_user_id=@actor",c,tx)){q.Parameters.AddWithValue("keys",keys);q.Parameters.AddWithValue("actor",recipient);await using var r=await q.ExecuteReaderAsync();while(await r.ReadAsync()){var f=JsonSerializer.Deserialize<JsonElement>(r.GetString(0));ids.Add(f.GetProperty("id").GetGuid());Check(f.GetProperty("source_id").ValueKind==JsonValueKind.Null&&f.GetProperty("basis_minor").ValueKind==JsonValueKind.Null&&f.GetProperty("percentage").ValueKind==JsonValueKind.Null,"Recipient cannot inspect assignment or compensation");var snapshot=f.GetProperty("consent_snapshot");Check(!snapshot.TryGetProperty("task",out _)&&!snapshot.TryGetProperty("contributorId",out _),"Recipient snapshot is a narrow whitelist");Check(snapshot.GetProperty("contributorRole").GetString() is "publisher" or "solver"&&snapshot.GetProperty("needTitle").GetString()!.Length>0,"Recipient retains FORGE role and genuine need");}}
 Check(ids.Count==3,"Exactly three bounded financial fixtures; no physical allocations");await tx.RollbackAsync();
}
foreach(var role in new[]{"publisher","solver"}){
 var actor=Guid.Parse(role=="publisher"?"d530592b-28f3-4ac7-8ccf-696046df0bff":"e4aaa47d-92e9-4e69-b3fb-4b3666074920");
 foreach(var scope in new[]{"forge_"+role,role=="publisher"?"forge_solver":"forge_publisher","trove","reuse","donor"}){
  var predicate=(string)asm.GetType("Conflumix.Api.HavenWorkspaceScope")!.GetMethod("Money",flags)!.Invoke(null,[scope])!;
  await using var tx=await c.BeginTransactionAsync();await using(var context=new NpgsqlCommand("SET TRANSACTION READ ONLY; SELECT set_config('app.haven_actor',@actor,true)",c,tx)){context.Parameters.AddWithValue("actor",actor.ToString());await context.ExecuteNonQueryAsync();}
  await using var q=new NpgsqlCommand("SELECT count(*) FROM app.haven_financial_contribution f WHERE f.id=ANY(@ids) AND "+predicate,c,tx);q.Parameters.AddWithValue("actor",actor);q.Parameters.AddWithValue("ids",ids.ToArray());var count=(long)(await q.ExecuteScalarAsync())!;Check(count==(scope=="forge_"+role?(role=="publisher"?1:2):0),role+" records isolated from "+scope);await tx.RollbackAsync();
 }
}
foreach(var actor in new[]{Guid.Parse("d530592b-28f3-4ac7-8ccf-696046df0bff"),recipient}){
 var notices=new List<Guid>();await using(var q=new NpgsqlCommand("SELECT id FROM app.notification WHERE entity_id=ANY(@ids) AND recipient_user_id=@actor AND type_code='haven_financial_confirmed'",c)){q.Parameters.AddWithValue("ids",ids.ToArray());q.Parameters.AddWithValue("actor",actor);await using var r=await q.ExecuteReaderAsync();while(await r.ReadAsync())notices.Add(r.GetGuid(0));}
 Check(notices.Count==1,"Exactly one confirmed notice per participant after repeated verification");
 var resolve=asm.GetType("Conflumix.Api.HavenNotificationDestinations")!.GetMethod("Resolve",flags)!;
 var destinations=await(Task<Dictionary<Guid,string>>)resolve.Invoke(null,[c,actor,notices.ToArray(),CancellationToken.None])!;
 Check(destinations.Count==1&&destinations.Values.Single().StartsWith(actor==recipient?"/dashboard/donations/contributions":"/dashboard/tasks/publisher/haven?tab=history&contributionId="),"Notification destination respects recipient and contributor role");
}
await using(var tx=await c.BeginTransactionAsync()){
 var actor=Guid.Parse("d530592b-28f3-4ac7-8ccf-696046df0bff");
 await using(var context=new NpgsqlCommand("SELECT set_config('app.haven_actor',@actor,true)",c,tx)){context.Parameters.AddWithValue("actor",actor.ToString());await context.ExecuteScalarAsync();}
 foreach(var change in new[]{"amount_minor=amount_minor+1","basis_minor=basis_minor+1","percentage=2","source_id=gen_random_uuid()","state='intent'"}){
  await tx.SaveAsync("guard");try{await using var q=new NpgsqlCommand("UPDATE app.haven_financial_contribution SET "+change+" WHERE id=ANY(@ids) AND contributor_user_id=@actor AND state='sandbox_confirmed'",c,tx);q.Parameters.AddWithValue("ids",ids.ToArray());q.Parameters.AddWithValue("actor",actor);await q.ExecuteNonQueryAsync();throw new Exception("Immutable financial guard accepted "+change);}catch(PostgresException e)when(e.SqlState is "23514" or "42501"){Check(true,"Database rejects immutable "+change);}await tx.RollbackAsync("guard");
 }
 await tx.RollbackAsync();
}
Console.WriteLine($"{checks} read-only privacy, marketplace isolation and notification checks passed.");
