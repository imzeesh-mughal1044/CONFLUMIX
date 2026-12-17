using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.RateLimiting;
using Conflumix.Api;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Npgsql;

// Isolated loopback host, genuine domain handlers/DB, simulated authenticated demo
// principal and provider HTTP. Real JWT isolation is covered by forge_payments.py.
// No connection to Safepay is made. Guarded cleanup removes all technical rows.
var workspace=new DirectoryInfo(Environment.CurrentDirectory);
while(workspace is not null&&!Directory.Exists(Path.Combine(workspace.FullName,"apps","api")))workspace=workspace.Parent;
if(workspace is null)throw new Exception("Run inside the CONFLUMIX workspace.");
Directory.SetCurrentDirectory(workspace.FullName);
var config=new ConfigurationBuilder().AddUserSecrets("358379f0-303c-4c1f-93b2-43f9d9d8cb9e").Build();
await using var source=NpgsqlDataSource.Create(config.GetConnectionString("Conflumix")!);
var record=JsonDocument.Parse(File.ReadAllText(".tmp/forge-manual-acceptance.json")).RootElement;
var task=record.GetProperty("taskId").GetGuid();var assignment=record.GetProperty("assignmentId").GetGuid();
await using(var existing=source.CreateCommand("SELECT EXISTS(SELECT 1 FROM app.payment WHERE forge_assignment_id=@assignment)"))
{existing.Parameters.AddWithValue("assignment",assignment);if((bool)(await existing.ExecuteScalarAsync())!)throw new Exception("Refusing technical test: acceptance assignment already has a payment.");}
ClaimsPrincipal principal;
await using(var q=source.CreateCommand("""
    SELECT u.auth_user_id,u.email,p.full_name FROM app.task_assignment a
    JOIN app.app_user u ON u.id=a.owner_user_id JOIN app.user_profile p ON p.user_id=u.id WHERE a.id=@id
    """))
{q.Parameters.AddWithValue("id",assignment);await using var r=await q.ExecuteReaderAsync();await r.ReadAsync();
 principal=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim("sub",r.GetGuid(0).ToString()),new Claim("email",r.GetString(1)),new Claim("user_metadata",JsonSerializer.Serialize(new{full_name=r.GetString(2)}))},"technical-fixture"));}
var builder=WebApplication.CreateBuilder();builder.Logging.ClearProviders();builder.Logging.AddConsole().SetMinimumLevel(LogLevel.Error);builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Services.AddAuthentication();builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(o=>o.AddPolicy("forge",_=>RateLimitPartition.GetNoLimiter("test")));
var databaseType=typeof(ForgePaymentEndpoints).Assembly.GetType("ConflumixDatabase")!;
builder.Services.AddSingleton(databaseType,Activator.CreateInstance(databaseType,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,null,[source],null)!);
builder.Services.AddSingleton(new ProfileStore(source));
var transport=new FakeProvider();
File.WriteAllText(".tmp/forge-concurrency-payment.json",JsonSerializer.Serialize(new{assignment,task,prefix=transport.Prefix}));
var providerConfig=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{
 ["Safepay:Environment"]="sandbox",["Safepay:ApiKey"]="sec_00000000-0000-0000-0000-000000000001",["Safepay:SecretKey"]="fixture"}).Build();
builder.Services.AddSingleton(new SafepaySandboxClient(new HttpClient(transport),providerConfig));
await using var app=builder.Build();app.Use(async(c,next)=>{c.User=principal;await next(c);});app.UseRateLimiter();app.UseAuthorization();app.MapForgePaymentEndpoints();await app.StartAsync();
try
{
 var address=app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
 using var http=new HttpClient{BaseAddress=new Uri(address)};var path=$"/api/tasks/{task}/payment";
 var results=await Task.WhenAll(Enumerable.Range(0,8).Select(_=>http.PostAsync(path+"/checkout",null)));
 foreach(var response in results.Where(r=>(int)r.StatusCode is not (200 or 409)))Console.WriteLine($"Unexpected response: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
 Check(results.All(r=>(int)r.StatusCode is 200 or 409),"Concurrent calls return resumable session or safe conflict");
 Check(results.Any(r=>r.IsSuccessStatusCode)&&transport.Starts==1,"Eight overlapping requests create exactly one provider tracker");
 foreach(var r in results)r.Dispose();
 var first=(await http.GetFromJsonAsync<JsonElement>(path)).GetProperty("payment");
 var payment=first.GetProperty("id").GetGuid();
 Check(first.GetProperty("attempts").EnumerateArray().All(x=>x.GetProperty("tracker").GetString()?.StartsWith(transport.Prefix,StringComparison.Ordinal)==true),"Reconciliation is restricted to this test's simulated trackers");
 File.WriteAllText(".tmp/forge-concurrency-payment.json",JsonSerializer.Serialize(new{payment,assignment,task,prefix=transport.Prefix}));
 Check(first.GetProperty("attempts").GetArrayLength()==1,"Exactly one shared attempt persisted");
 transport.State="TRACKER_STARTED";using(var r=await http.PostAsync(path+"/verify",null))Check(r.IsSuccessStatusCode,"Pending reporter verification succeeds");
 using(var r=await http.PostAsync(path+"/checkout",null))Check(r.IsSuccessStatusCode&&transport.Starts==1,"Pending checkout reuses existing tracker");
 transport.State="TRACKER_CANCELLED";using(var r=await http.PostAsync(path+"/verify",null))Check(r.IsSuccessStatusCode,"Terminal cancellation reconciles");
 transport.State="TRACKER_STARTED";using(var r=await http.PostAsync(path+"/checkout",null))Check(r.IsSuccessStatusCode&&transport.Starts==2,"Confirmed terminal tracker permits exactly one retry");
 var second=(await http.GetFromJsonAsync<JsonElement>(path)).GetProperty("payment");Check(second.GetProperty("attempts").GetArrayLength()==2,"Retry retains previous attempt history");
 transport.State="TRACKER_ENDED";using(var r=await http.PostAsync(path+"/verify",null))Check(r.IsSuccessStatusCode,"Retry can be verified through shared reporter adapter");
 using(var r=await http.PostAsync(path+"/checkout",null))Check((int)r.StatusCode==409&&transport.Starts==2,"Verified assignment cannot create another tracker");
 // An unsuccessful response from setup is uncertain: tested separately by the domain's durable initializing/reconciliation gate.
 Console.WriteLine("PASS: isolated technical provider host only; no Sandbox payment session was initiated.");
}
finally{await app.StopAsync();}
static void Check(bool value,string message){if(!value)throw new Exception(message);Console.WriteLine("PASS: "+message);}

sealed class FakeProvider:HttpMessageHandler
{
 public int Starts;public string State="TRACKER_STARTED";public readonly string Prefix="track_technical_concurrency_"+Guid.NewGuid().ToString("N");
 protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r,CancellationToken ct)
 {
  object data;
  if(r.Method==HttpMethod.Post&&r.RequestUri!.AbsolutePath=="/order/payments/v3/")
  {var index=Interlocked.Increment(ref Starts);await Task.Delay(1500,ct);data=new{tracker=new{token=Prefix+"_"+index}};}
  else if(r.Method==HttpMethod.Post&&r.RequestUri!.AbsolutePath=="/client/passport/v1/token")data="fixture_passport";
  else if(r.Method==HttpMethod.Get&&r.RequestUri!.AbsolutePath.StartsWith("/reporter/api/v1/payments/"))
   data=new{state=State,token=r.RequestUri.Segments.Last(),purchase_totals=new{quote_amount=new{amount=10000,currency="PKR"}}};
  else throw new Exception("Unexpected external operation");
  return new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(new{data})};
 }
}
