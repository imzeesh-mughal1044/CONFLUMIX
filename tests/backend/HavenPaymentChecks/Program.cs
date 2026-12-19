using System.Net;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Conflumix.Api;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Npgsql;

// Fake transport is confined to this executable. No request can reach Safepay.
var cfg=new ConfigurationBuilder().AddUserSecrets("358379f0-303c-4c1f-93b2-43f9d9d8cb9e").Build();
using var manifest=JsonDocument.Parse(await File.ReadAllTextAsync(".tmp/haven-task2-live.json"));
var intent=manifest.RootElement.GetProperty("financial")[0].GetGuid();
await using var source=NpgsqlDataSource.Create(cfg.GetConnectionString("Conflumix")!);await using var db=await source.OpenConnectionAsync();
Guid actor,auth;string email;await using(var q=new NpgsqlCommand("SELECT r.donor_user_id,u.auth_user_id,u.email FROM app.donation_resource r JOIN app.app_user u ON u.id=r.donor_user_id WHERE r.id=@id",db)){q.Parameters.AddWithValue("id",manifest.RootElement.GetProperty("resources")[0].GetGuid());await using var r=await q.ExecuteReaderAsync();if(!await r.ReadAsync())throw new Exception("Expected exact technical intent is absent.");actor=r.GetGuid(0);auth=r.GetGuid(1);email=r.GetString(2);}
var principal=new ClaimsPrincipal(new ClaimsIdentity([new("sub",auth.ToString()),new("email",email)],"fixture"));
var assembly=typeof(HavenContributionPolicy).Assembly;var database=Activator.CreateInstance(assembly.GetTypes().Single(t=>t.Name=="ConflumixDatabase"),source)!;
var method=typeof(HavenContributionEndpoints).GetMethod("ChangeMoneyPayment",BindingFlags.Static|BindingFlags.NonPublic)!;
var reconcile=typeof(HavenContributionEndpoints).GetMethod("TryProcessMoneyWebhook",BindingFlags.Static|BindingFlags.NonPublic)!;
var config=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{["Safepay:Environment"]="sandbox",["Safepay:ApiKey"]="sec_"+Guid.NewGuid(),["Safepay:SecretKey"]="synthetic-test-only",["Safepay:ReturnBaseUrl"]="http://localhost:3000"}).Build();
var fake=new FakeProvider();var provider=new SafepaySandboxClient(new HttpClient(fake),config);var profiles=new ProfileStore(source);var checks=0;
void Check(bool value,string label){if(!value)throw new Exception(label);checks++;Console.WriteLine("PASS "+label);}
async Task<IResult> Change(string operation){var request=new DefaultHttpContext().Request;request.ContentLength=0;return await (Task<IResult>)method.Invoke(null,[intent,operation,request,principal,profiles,database,provider,CancellationToken.None])!;}
async Task<string?> State(){await using var tx=await db.BeginTransactionAsync();await using(var actorContext=new NpgsqlCommand("SELECT set_config('app.haven_actor',@actor,true)",db,tx)){actorContext.Parameters.AddWithValue("actor",actor.ToString());await actorContext.ExecuteScalarAsync();}await using var q=new NpgsqlCommand("SELECT state FROM app.haven_financial_contribution WHERE id=@id",db,tx);q.Parameters.AddWithValue("id",intent);var state=(string?)await q.ExecuteScalarAsync();await tx.RollbackAsync();return state;}
var first=await Change("checkout");Check(first is IStatusCodeHttpResult{StatusCode:200},"Separate HAVEN checkout uses fake shared provider");Check(fake.Setups==1&&fake.Amount==10001,"Provider receives exact consented minor amount");Check(await State()=="pending_payment","Intent pending is distinct from confirmation");
var resumed=await Change("checkout");Check(resumed is IStatusCodeHttpResult{StatusCode:200}&&fake.Setups==1,"Repeated checkout resumes one tracker without duplicate attempt");
await using(var q=new NpgsqlCommand("SELECT count(*) FROM app.payment_attempt WHERE haven_contribution_id=@id",db)){q.Parameters.AddWithValue("id",intent);Check((long)(await q.ExecuteScalarAsync())! ==1,"One persisted shared payment attempt");}
fake.State="TRACKER_ENDED";await Change("verify");Check(await State()=="sandbox_confirmed","Authoritative fake reporter confirms exact subject");
fake.State="TRACKER_CANCELLED";await Change("verify");Check(await State()=="sandbox_confirmed","Confirmed payment cannot be downgraded by later terminal observation");
Check(!(bool)await(Task<bool>)reconcile.Invoke(null,[db,provider,"track_unknown",Guid.NewGuid(),CancellationToken.None])!,"Unrelated trackers are left for other marketplace dispatch");
fake.State="TRACKER_ENDED";Check((bool)await(Task<bool>)reconcile.Invoke(null,[db,provider,fake.Tracker,Guid.NewGuid(),CancellationToken.None])!,"Shared worker dispatch recognizes only HAVEN tracker");
foreach(var mode in new[]{"trove","reuse","forge","haven"}){var id=Guid.NewGuid();var tracker=await provider.StartAsync(id,12345,mode,CancellationToken.None);var url=await provider.ResumeAsync(id,tracker,mode,CancellationToken.None);Check(new Uri(url).Host=="sandbox.api.getsafepay.com",mode+" retains shared hosted transport");Check(Uri.UnescapeDataString(url).Contains(mode switch{"forge"=>"/dashboard/tasks/work/","haven"=>"/account/donations/contributions",_=>mode=="trove"?"/new-products/checkout/result/":"/reuse/checkout/result/"}),mode+" return route stays isolated");}
Console.WriteLine($"{checks} payment checks passed. No real provider call or payment occurred. Exact technical payment rows require manifest cleanup.");

sealed class FakeProvider:HttpMessageHandler{
 public int Setups;public long Amount;public string State="TRACKER_STARTED";public string Tracker="track_haven_technical_"+Guid.NewGuid().ToString("N");
 protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct){
  if(request.RequestUri?.Host!="sandbox.api.getsafepay.com")throw new Exception("Unexpected transport destination.");object body;
  if(request.RequestUri.AbsolutePath=="/order/payments/v3/"){using var payload=JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct));Amount=payload.RootElement.GetProperty("amount").GetInt64();Setups++;body=new{data=new{tracker=new{token=Tracker}}};}
  else if(request.RequestUri.AbsolutePath=="/client/passport/v1/token")body=new{data="synthetic-passport"};
  else if(request.RequestUri.AbsolutePath.StartsWith("/reporter/api/v1/payments/"))body=new{data=new{state=State,token=Tracker,purchase_totals=new{quote_amount=new{amount=Amount,currency="PKR"}}}};
  else throw new Exception("Unexpected fake provider endpoint.");
  return new(HttpStatusCode.OK){Content=new StringContent(JsonSerializer.Serialize(body),Encoding.UTF8,"application/json")};
 }
}
