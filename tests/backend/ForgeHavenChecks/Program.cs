using System.Net;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Conflumix.Api;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Npgsql;

// Explicit bounded technical intents only. No real provider transport, task changes or migrations.
// Manifest is persisted BEFORE confirmation; guarded privileged cleanup is a separate lead-authorized step.
var cfg=new ConfigurationBuilder().AddUserSecrets("358379f0-303c-4c1f-93b2-43f9d9d8cb9e").Build();
var cs=new NpgsqlConnectionStringBuilder(cfg.GetConnectionString("Conflumix")){Port=6543,Pooling=false,MaxAutoPrepare=0};
await using var source=NpgsqlDataSource.Create(cs.ConnectionString);
var asm=typeof(HavenContributionPolicy).Assembly;
var database=Activator.CreateInstance(asm.GetTypes().Single(t=>t.Name=="ConflumixDatabase"),source)!;
var profiles=new ProfileStore(source);var checks=0;
var assignment=Guid.Parse("f1113c55-f5ee-4173-baa4-101195d6df46");
var need=Guid.Parse("614976da-ae93-4a35-8faf-bba8110136fd");
var manifestPath=".tmp/forge-haven/technical-intents.json";
var existing=File.Exists(manifestPath)?JsonSerializer.Deserialize<JsonElement[]>(File.ReadAllText(manifestPath))!:[];
if(existing.Length>0&&!args.Contains("--resume"))throw new Exception("Inspect the technical manifest; explicit --resume reuses its exact request keys.");
var entries=existing.Cast<object>().ToList();
void Check(bool ok,string label){if(!ok)throw new Exception(label);checks++;Console.WriteLine("PASS "+label);}
async Task<IResult> Invoke(string name,params object?[] args)=>await(Task<IResult>)typeof(HavenContributionEndpoints).GetMethod(name,BindingFlags.NonPublic|BindingFlags.Static)!.Invoke(null,args)!;
JsonElement Value(IResult result)=>JsonSerializer.SerializeToElement(((IValueHttpResult)result).Value,new JsonSerializerOptions(JsonSerializerDefaults.Web));
async Task<(Guid Id,ClaimsPrincipal Principal)> Participant(string role){await using var c=await source.OpenConnectionAsync();await using var q=new NpgsqlCommand("SELECT u.id,u.auth_user_id,u.email FROM app.task_assignment a JOIN app.app_user u ON u.id="+(role=="publisher"?"a.owner_user_id":"a.solver_user_id")+" WHERE a.id=@id",c);q.Parameters.AddWithValue("id",assignment);await using var r=await q.ExecuteReaderAsync();if(!await r.ReadAsync())throw new Exception("Retained acceptance assignment unavailable");return(r.GetGuid(0),new ClaimsPrincipal(new ClaimsIdentity([new("sub",r.GetGuid(1).ToString()),new("email",r.GetString(2))],"bounded-test")));}
async Task<JsonElement> Quote(HavenFinancialInput input,ClaimsPrincipal who){var result=await Invoke("PreviewMoney",input,who,profiles,database,CancellationToken.None);Check(result is IStatusCodeHttpResult{StatusCode:200},"Authoritative preview "+input.Mechanism+" "+input.Percentage);return Value(result);}
async Task<Guid> Confirm(HavenFinancialInput input,ClaimsPrincipal who,int parallel=1){entries.Add(new{input.ClientRequestId,input.Workspace,input.SourceId,input.NeedId,input.ConsentDigest});await File.WriteAllTextAsync(manifestPath,JsonSerializer.Serialize(entries));var results=await Task.WhenAll(Enumerable.Range(0,parallel).Select(_=>Invoke("ConfirmMoney",input,who,profiles,database,CancellationToken.None)));Check(results.All(r=>r is IStatusCodeHttpResult{StatusCode:200 or 201}),"Concurrent confirmations succeed or replay");var ids=results.Select(r=>Value(r).GetProperty("id").GetGuid()).Distinct().ToArray();Check(ids.Length==1,"One intent per explicit request key");return ids[0];}
async Task<IResult> Pay(Guid id,string operation,ClaimsPrincipal who,SafepaySandboxClient provider){var request=new DefaultHttpContext().Request;request.ContentLength=0;return await Invoke("ChangeMoneyPayment",id,operation,request,who,profiles,database,provider,CancellationToken.None);}
var fake=new FakeProvider();var payCfg=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{["Safepay:Environment"]="sandbox",["Safepay:ApiKey"]="sec_"+Guid.NewGuid(),["Safepay:SecretKey"]="synthetic-only",["Safepay:ReturnBaseUrl"]="http://localhost:3000"}).Build();var provider=new SafepaySandboxClient(new HttpClient(fake),payCfg);
var publisher=await Participant("publisher");var solver=await Participant("solver");
Check(publisher.Id!=solver.Id,"Retained assignment has distinct real participants");
var intents=new Dictionary<string,Guid>();
if(!args.Contains("--verify-existing")){
foreach(var role in new[]{"publisher","solver"}){
 var who=role=="publisher"?publisher:solver;var scope="forge_"+role;
 var input=new HavenFinancialInput(need,scope,Percentage:role=="publisher"?4:3,SourceId:assignment,ClientRequestId:existing.FirstOrDefault(e=>e.GetProperty("Workspace").GetString()==scope&&e.GetProperty("SourceId").ValueKind==JsonValueKind.String) is var old&&old.ValueKind==JsonValueKind.Object?old.GetProperty("ClientRequestId").GetGuid():Guid.NewGuid(),Workspace:scope);
 foreach(var rate in new decimal[]{0,1,role=="publisher"?4:3,5,1.25m}){var quote=await Quote(input with{Percentage=rate},who.Principal);var s=quote.GetProperty("summary");Check(s.GetProperty("basisMinor").GetInt64()==10000&&s.GetProperty("amountMinor").GetInt64()==(long)(100*rate),"Exact persisted compensation and decimal calculation");Check(quote.GetProperty("canConfirm").GetBoolean()==(rate>0),"Zero is preview-only");if(role=="publisher")Check(s.GetProperty("publisherCommitmentMinor").GetInt64()==10000+(long)(100*rate),"Publisher support is additional to unchanged compensation");}
 foreach(var bad in new decimal[]{-1,.99m,5.01m,1.001m})Check(await Invoke("PreviewMoney",input with{Percentage=bad},who.Principal,profiles,database,CancellationToken.None) is IStatusCodeHttpResult{StatusCode:409},"Invalid percentage rejected");
 Check(await Invoke("PreviewMoney",input,role=="publisher"?solver.Principal:publisher.Principal,profiles,database,CancellationToken.None) is IStatusCodeHttpResult{StatusCode:409},"Unrelated assignment role rejected");
 Check(await Invoke("PreviewMoney",input with{SourceId=Guid.NewGuid()},who.Principal,profiles,database,CancellationToken.None) is IStatusCodeHttpResult{StatusCode:409},"Fabricated source rejected");
 Check(await Invoke("PreviewMoney",input with{Workspace=role=="publisher"?"forge_solver":"forge_publisher"},who.Principal,profiles,database,CancellationToken.None) is IStatusCodeHttpResult{StatusCode:409},"Mechanism and workspace impersonation rejected");
 Check(await Invoke("ConfirmMoney",input,who.Principal,profiles,database,CancellationToken.None) is IStatusCodeHttpResult{StatusCode:400},"Missing explicit preview consent rejected");
 var valid=await Quote(input,who.Principal);input=input with{ConsentDigest=valid.GetProperty("consentDigest").GetString()};
 Check(await Invoke("ConfirmMoney",input with{Percentage=2,ClientRequestId=Guid.NewGuid()},who.Principal,profiles,database,CancellationToken.None) is IStatusCodeHttpResult{StatusCode:409},"Changed financial summary requires reconfirmation");
 intents[role]=await Confirm(input,who.Principal,role=="publisher"?4:1);
 Check(await Invoke("ReadMoney",intents[role],role=="publisher"?solver.Principal:publisher.Principal,profiles,database,new DefaultHttpContext(),CancellationToken.None) is IStatusCodeHttpResult{StatusCode:404},"Cross-account detail hidden");
 var own=Value(await Invoke("ReadMoney",intents[role],who.Principal,profiles,database,new DefaultHttpContext(),CancellationToken.None));Check(own.GetProperty("returnPath").GetString()==$"/dashboard/tasks/{role}/haven","Trusted role payment return");
}
// All checkout traffic is intercepted by FakeProvider below.
var payments=await Task.WhenAll(Enumerable.Range(0,4).Select(_=>Pay(intents["publisher"],"checkout",publisher.Principal,provider)));
Check(payments.Any(p=>p is IStatusCodeHttpResult{StatusCode:200})&&payments.All(p=>p is IStatusCodeHttpResult{StatusCode:200 or 409}),"Concurrent checkout shares initializing or pending subject");
Check(fake.Setups==1&&fake.Amount==400,"One fake setup with exact publisher contribution");
fake.State="TRACKER_ENDED";await Pay(intents["publisher"],"verify",publisher.Principal,provider);await Pay(intents["publisher"],"verify",publisher.Principal,provider);
var confirmed=Value(await Invoke("ReadMoney",intents["publisher"],publisher.Principal,profiles,database,new DefaultHttpContext(),CancellationToken.None));
Check(confirmed.GetProperty("contribution").GetProperty("state").GetString()=="sandbox_confirmed","Repeated simulated verification persists one confirmation");
Check(confirmed.GetProperty("contribution").GetProperty("confirmed_at").ValueKind==JsonValueKind.String,"Confirmation date comes from persisted verified attempt");
fake.State="TRACKER_CANCELLED";await Pay(intents["publisher"],"verify",publisher.Principal,provider);Check(await Pay(intents["publisher"],"checkout",publisher.Principal,provider) is IStatusCodeHttpResult{StatusCode:409},"Confirmed contribution cannot be downgraded or repaid");
fake.Reset();await Pay(intents["solver"],"checkout",solver.Principal,provider);fake.State="TRACKER_ENDED";fake.Amount++;
await Pay(intents["solver"],"verify",solver.Principal,provider);var mismatch=Value(await Invoke("ReadMoney",intents["solver"],solver.Principal,profiles,database,new DefaultHttpContext(),CancellationToken.None));Check(mismatch.GetProperty("contribution").GetProperty("state").GetString()=="reconciliation_required","Provider amount mismatch cannot confirm");
var direct=new HavenFinancialInput(need,Amount:12.34m,ClientRequestId:Guid.NewGuid(),Workspace:"forge_solver");var d=await Quote(direct,solver.Principal);direct=direct with{ConsentDigest=d.GetProperty("consentDigest").GetString()};var directId=await Confirm(direct,solver.Principal);Check(await Invoke("CancelMoneyIntent",directId,solver.Principal,profiles,database,CancellationToken.None) is IStatusCodeHttpResult{StatusCode:200},"Independent direct intent can be cancelled unpaid");Check(await Pay(directId,"checkout",solver.Principal,provider) is IStatusCodeHttpResult{StatusCode:409},"Cancelled direct intent cannot pay");
}else{
 foreach(var role in new[]{"publisher","solver"}){var who=role=="publisher"?publisher:solver;await using var c=await source.OpenConnectionAsync();await using var tx=await c.BeginTransactionAsync();await using(var context=new NpgsqlCommand("SELECT set_config('app.haven_actor',@actor,true)",c,tx)){context.Parameters.AddWithValue("actor",who.Id.ToString());await context.ExecuteScalarAsync();}await using var q=new NpgsqlCommand("SELECT id FROM app.haven_financial_contribution WHERE contributor_user_id=@actor AND client_request_id=ANY(@keys) AND mechanism=@mechanism",c,tx);q.Parameters.AddWithValue("actor",who.Id);q.Parameters.AddWithValue("keys",existing.Select(e=>e.GetProperty("ClientRequestId").GetGuid()).Distinct().ToArray());q.Parameters.AddWithValue("mechanism","forge_"+role);intents[role]=(Guid)(await q.ExecuteScalarAsync())!;await tx.RollbackAsync();}
}
await using(var c=await source.OpenConnectionAsync()){
 await using var tx=await c.BeginTransactionAsync();await using(var context=new NpgsqlCommand("SELECT set_config('app.haven_actor',@actor,true)",c,tx)){context.Parameters.AddWithValue("actor",publisher.Id.ToString());await context.ExecuteScalarAsync();}
 await using(var q=new NpgsqlCommand("SELECT count(*) FROM app.payment_attempt WHERE haven_contribution_id=@id",c,tx)){q.Parameters.AddWithValue("id",intents["publisher"]);Check((long)(await q.ExecuteScalarAsync())! ==1,"Exactly one shared attempt after concurrency");}
 await using(var q=new NpgsqlCommand("SELECT count(*) FROM app.notification WHERE entity_id=@id AND type_code='haven_financial_confirmed' AND recipient_user_id=@actor",c,tx)){q.Parameters.AddWithValue("actor",publisher.Id);q.Parameters.AddWithValue("id",intents["publisher"]);Check((long)(await q.ExecuteScalarAsync())! ==1,"Contributor callback notification deduplicated");}
 await using(var q=new NpgsqlCommand("SELECT agreed_compensation=100 AND NOT EXISTS(SELECT 1 FROM app.payment WHERE forge_assignment_id=a.id) FROM app.task_assignment a WHERE id=@id",c,tx)){q.Parameters.AddWithValue("id",assignment);Check(await q.ExecuteScalarAsync() is true,"Task compensation and compensation payment untouched");}
 await tx.RollbackAsync();
}
Console.WriteLine($"{checks} FORGE–HAVEN checks passed. Technical manifest requires exact guarded cleanup; no provider calls escaped fake transport.");

sealed class FakeProvider:HttpMessageHandler{
 public int Setups;public long Amount;public string State="TRACKER_STARTED",Tracker="track_forge_haven_test_"+Guid.NewGuid().ToString("N");
 public void Reset(){State="TRACKER_STARTED";Tracker="track_forge_haven_test_"+Guid.NewGuid().ToString("N");}
 protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct){
  if(request.RequestUri?.Host!="sandbox.api.getsafepay.com")throw new Exception("Unexpected transport destination");object body;
  if(request.RequestUri.AbsolutePath=="/order/payments/v3/"){using var payload=JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct));Amount=payload.RootElement.GetProperty("amount").GetInt64();Interlocked.Increment(ref Setups);await Task.Delay(150,ct);body=new{data=new{tracker=new{token=Tracker}}};}
  else if(request.RequestUri.AbsolutePath=="/client/passport/v1/token")body=new{data="synthetic-passport"};
  else if(request.RequestUri.AbsolutePath.StartsWith("/reporter/api/v1/payments/"))body=new{data=new{state=State,token=Tracker,purchase_totals=new{quote_amount=new{amount=Amount,currency="PKR"}}}};
  else throw new Exception("Unexpected fake endpoint");
  return new(HttpStatusCode.OK){Content=new StringContent(JsonSerializer.Serialize(body),Encoding.UTF8,"application/json")};
 }
}
