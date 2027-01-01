using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Conflumix.Api;
using Microsoft.Extensions.Configuration;
using Npgsql;

// Bounded technical persistence test on the explicitly retained acceptance assignment.
// Reporter HTTP is stubbed IN THIS TEST PROCESS ONLY. Never submits to Safepay.
// Remove technical payment/attempt/notices/event with guarded MCP cleanup before manual checkout.
var cfg=new ConfigurationBuilder().AddUserSecrets("358379f0-303c-4c1f-93b2-43f9d9d8cb9e").AddEnvironmentVariables().Build();
if(args.Contains("--webhook-only"))
{
    var baseUrl=Environment.GetEnvironmentVariable("FORGE_WEBHOOK_TEST_BASE")??"http://127.0.0.1:5001";
    using var client=new HttpClient{BaseAddress=new Uri(baseUrl),Timeout=TimeSpan.FromSeconds(20)};
    var eventToken="evt_technical_forge_proxy_"+Guid.NewGuid().ToString("N");
    var payload=JsonSerializer.Serialize(new{token=eventToken,type="technical.check",merchant_api_key=cfg["Safepay:ApiKey"],data=new{tracker="track_technical_proxy"}});
    var signed=Convert.ToHexString(HMACSHA512.HashData(Encoding.UTF8.GetBytes(cfg["Safepay:WebhookSecret"]!),Encoding.UTF8.GetBytes(payload)));
    async Task<int> Send(string signature){using var request=new HttpRequestMessage(HttpMethod.Post,"/api/payments/safepay/webhook"){Content=new StringContent(payload,Encoding.UTF8,"application/json")};request.Headers.Add("X-SFPY-SIGNATURE",signature);using var response=await client.SendAsync(request);return (int)response.StatusCode;}
    if(await Send(new string('0',128))!=401)throw new Exception("Invalid signature was not rejected.");
    if(await Send(signed)!=200||await Send(signed)!=200)throw new Exception("Signed synthetic replay failed.");
    File.WriteAllText(".tmp/forge-proxy-event.json",JsonSerializer.Serialize(new{eventToken}));
    Console.WriteLine("PASS: webhook signature validation and synthetic replay through "+new Uri(baseUrl).Host);
    return;
}
if(args.Contains("--adapter-only"))
{
    var transport=new CheckoutTransport();
    var config=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> {
        ["Safepay:Environment"]="sandbox",["Safepay:ApiKey"]="sec_00000000-0000-0000-0000-000000000001",
        ["Safepay:SecretKey"]="technical-fixture",["Safepay:ReturnBaseUrl"]="http://localhost:3000"}).Build();
    var adapter=new SafepaySandboxClient(new HttpClient(transport),config);var id=Guid.NewGuid();
    await adapter.StartAsync(id,12345,CancellationToken.None);
    using(var payload=JsonDocument.Parse(transport.LastBody!))
        Check(payload.RootElement.GetProperty("metadata").GetProperty("order_id").GetGuid()==id,"Existing merchandise setup metadata preserved");
    await adapter.StartAsync(id,12345,"forge",CancellationToken.None);
    using(var payload=JsonDocument.Parse(transport.LastBody!))
    {Check(payload.RootElement.GetProperty("amount").GetInt64()==12345,"Shared adapter preserves minor-unit amount");
        var metadata=payload.RootElement.GetProperty("metadata");
        Check(metadata.GetProperty("order_id").GetGuid()==id,"FORGE subject uses the provider-supported order reference");
        Check(metadata.GetProperty("source").GetString()=="hosted"&&metadata.EnumerateObject().Count()==2&&!metadata.TryGetProperty("assignment_id",out _),"FORGE setup excludes unsupported provider metadata keys");}
    foreach(var mode in new[]{"trove","reuse","forge"})
    {
        var url=new Uri(await adapter.ResumeAsync(id,"track_technical",mode,CancellationToken.None));
        var query=System.Web.HttpUtility.ParseQueryString(url.Query);var returned=new Uri(query["redirect_url"]!);
        Check(url.Host=="sandbox.api.getsafepay.com"&&query["tracker"]=="track_technical","Shared hosted Sandbox transport: "+mode);
        Check(returned.AbsolutePath==(mode=="forge"?$"/dashboard/tasks/work/{id}":$"/{(mode=="trove"?"new-products":"reuse")}/checkout/result/{id}"),"Domain return route: "+mode);
        if(mode=="forge")Check(returned.Query=="?verifyPayment=1"&&returned.Fragment=="#payment","FORGE query and fragment are well formed");
    }
    try{await adapter.ResumeAsync(id,"track_technical","unknown",CancellationToken.None);throw new Exception("Unsupported mode accepted");}
    catch(ArgumentOutOfRangeException){Check(true,"Unapproved marketplace remains excluded");}
    return;
}
var manifest=JsonDocument.Parse(File.ReadAllText(".tmp/forge-manual-acceptance.json")).RootElement;
var task=manifest.GetProperty("taskId").GetGuid();var assignment=manifest.GetProperty("assignmentId").GetGuid();
await using var db=new NpgsqlConnection(cfg.GetConnectionString("Conflumix"));await db.OpenAsync();
var payment=Guid.NewGuid();var attempt=Guid.NewGuid();var tracker="track_technical_forge_"+attempt.ToString("N");
await using(var q=new NpgsqlCommand("""
    INSERT INTO app.payment(id,mode,subject_type,subject_id,forge_assignment_id,payer_user_id,method,state,amount_minor,currency)
    SELECT @payment,'forge','task_assignment',id,id,owner_user_id,'safepay_sandbox','pending_sandbox',agreed_compensation*100,'PKR'
    FROM app.task_assignment WHERE id=@assignment;
    INSERT INTO app.payment_attempt(id,payment_id,forge_assignment_id,provider,environment,state,amount_minor,currency,tracker_token)
    VALUES(@attempt,@payment,@assignment,'safepay','sandbox','pending',10000,'PKR',@tracker);
    """,db))
{q.Parameters.AddWithValue("payment",payment);q.Parameters.AddWithValue("assignment",assignment);q.Parameters.AddWithValue("attempt",attempt);q.Parameters.AddWithValue("tracker",tracker);await q.ExecuteNonQueryAsync();}
File.WriteAllText(".tmp/forge-technical-payment.json",JsonSerializer.Serialize(new{payment,attempt,tracker,task,assignment}));
var handler=new Reporter{Tracker=tracker};
var provider=new SafepaySandboxClient(new HttpClient(handler),cfg);
Check(provider.IsConfigured,"Shared Sandbox configuration available (secrets withheld)");
var reconcile=typeof(ForgePaymentEndpoints).GetMethod("Reconcile",BindingFlags.NonPublic|BindingFlags.Static)!;
async Task Observe(string state,long amount=10000,string currency="PKR")
{handler.State=state;handler.Amount=amount;handler.Currency=currency;await (Task)reconcile.Invoke(null,[db,provider,task,null,null,CancellationToken.None])!;}
async Task<string> State(){await using var q=new NpgsqlCommand("SELECT state FROM app.payment WHERE id=@id",db);q.Parameters.AddWithValue("id",payment);return (string)(await q.ExecuteScalarAsync())!;}
async Task<long> Notices(){await using var q=new NpgsqlCommand("SELECT count(*) FROM app.notification WHERE dedupe_key=@key",db);q.Parameters.AddWithValue("key",$"forge-payment:{payment}:verified");return (long)(await q.ExecuteScalarAsync())!;}
await Observe("TRACKER_STARTED");Check(await State()=="pending_sandbox","Nonterminal tracker remains pending");
await Observe("TRACKER_CANCELLED");Check(await State()=="sandbox_cancelled","Provider-confirmed cancellation is unpaid");
await Observe("TRACKER_EXPIRED");Check(await State()=="sandbox_expired","Provider-confirmed expiry is unpaid");
await Observe("TRACKER_REVERSED");Check(await State()=="sandbox_failed","Reversed tracker remains unpaid");
await Observe("TRACKER_ENDED",9999);Check(await State()=="reconciliation_required","Wrong provider amount blocks settlement");
await Observe("TRACKER_ENDED",10000,"USD");Check(await State()=="reconciliation_required","Wrong currency blocks settlement");
await Observe("TRACKER_ENDED");Check(await State()=="sandbox_confirmed","Matching reporter confirms Sandbox payment");
Check(await Notices()==2,"Both participants receive exactly one FORGE verified notice");
await Observe("TRACKER_ENDED");await Observe("TRACKER_CANCELLED");
Check(await State()=="sandbox_confirmed"&&await Notices()==2,"Repeated/stale provider events cannot downgrade or duplicate confirmation");
// Snapshot FK and immutable identity must reject changing authoritative compensation.
try{await using var q=new NpgsqlCommand("UPDATE app.payment SET amount_minor=1 WHERE id=@id",db);q.Parameters.AddWithValue("id",payment);await q.ExecuteNonQueryAsync();throw new Exception("Compensation update accepted");}
catch(PostgresException e) when(e.SqlState=="23514"){Check(true,"Database rejects changing FORGE payment amount");}
try{await using var q=new NpgsqlCommand("UPDATE app.payment_attempt SET amount_minor=1 WHERE id=@id",db);q.Parameters.AddWithValue("id",attempt);await q.ExecuteNonQueryAsync();throw new Exception("Attempt mismatch accepted");}
catch(PostgresException e) when(e.SqlState=="23503"){Check(true,"Database rejects attempt/payment amount mismatch");}

// Raw webhook signature and event deduplication at the actual shared receiver.
using var http=new HttpClient{BaseAddress=new Uri("http://localhost:5000")};
var token="evt_technical_forge_"+attempt.ToString("N");
var body=JsonSerializer.Serialize(new{token,type="technical.check",merchant_api_key=cfg["Safepay:ApiKey"],data=new{tracker}});
var signature=Convert.ToHexString(HMACSHA512.HashData(Encoding.UTF8.GetBytes(cfg["Safepay:WebhookSecret"]!),Encoding.UTF8.GetBytes(body)));
async Task<int> Webhook(string sig){using var m=new HttpRequestMessage(HttpMethod.Post,"/api/payments/safepay/webhook"){Content=new StringContent(body,Encoding.UTF8,"application/json")};m.Headers.Add("X-SFPY-SIGNATURE",sig);using var r=await http.SendAsync(m);return (int)r.StatusCode;}
Check(await Webhook(new string('0',128))==401,"Invalid raw-body signature rejected");
Check(await Webhook(signature)==200&&await Webhook(signature)==200,"Signed synthetic replay accepted idempotently");
await using(var q=new NpgsqlCommand("SELECT count(*) FROM app.payment_provider_event WHERE event_token=@token",db))
{q.Parameters.AddWithValue("token",token);Check((long)(await q.ExecuteScalarAsync())! ==1,"Only one shared provider event persisted");}
File.WriteAllText(".tmp/forge-technical-payment.json",JsonSerializer.Serialize(new{payment,attempt,tracker,task,assignment,eventToken=token}));
Console.WriteLine("PASS: technical provider fixtures only; no real provider-originated webhook or charge claimed.");
void Check(bool ok,string label){if(!ok)throw new Exception(label);Console.WriteLine("PASS: "+label);}

sealed class Reporter:HttpMessageHandler
{
 public string State="TRACKER_STARTED",Tracker="",Currency="PKR";public long Amount=10000;
 protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
 {
  if(request.Method!=HttpMethod.Get||!request.RequestUri!.AbsolutePath.StartsWith("/reporter/api/v1/payments/"))throw new Exception("Unexpected provider mutation attempted");
  return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(new{data=new{state=State,token=Tracker,purchase_totals=new{quote_amount=new{amount=Amount,currency=Currency}}}})});
 }
}

sealed class CheckoutTransport:HttpMessageHandler
{
 public string? LastBody;
 protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
 {
  if(request.Method!=HttpMethod.Post)throw new Exception("Unexpected checkout transport");
  LastBody=await request.Content!.ReadAsStringAsync(ct);
  object response=request.RequestUri!.AbsolutePath=="/order/payments/v3/"
      ?new{data=(object)new{tracker=new{token="track_technical"}}}:new{data=(object)"technical_passport"};
  return new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(response)};
 }
}
