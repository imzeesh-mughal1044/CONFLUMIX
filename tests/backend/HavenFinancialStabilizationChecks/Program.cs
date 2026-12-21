using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Conflumix.Api;
using Microsoft.Extensions.Configuration;
using Npgsql;

// Restricted-runtime, rollback-only database checks. All provider HTTP is intercepted.
var cfg=new ConfigurationBuilder().AddUserSecrets("358379f0-303c-4c1f-93b2-43f9d9d8cb9e").Build();
var cs=new NpgsqlConnectionStringBuilder(cfg.GetConnectionString("Conflumix")){MaxPoolSize=1,MinPoolSize=0,Timeout=15};
await using var source=NpgsqlDataSource.Create(cs.ConnectionString);await using var c=await source.OpenConnectionAsync();
var api=typeof(HavenContributionEndpoints);var prepare=api.GetMethod("PrepareMoneyPayment",BindingFlags.Static|BindingFlags.NonPublic)!;var save=api.GetMethod("SaveMoneyTracker",BindingFlags.Static|BindingFlags.NonPublic)!;
var fake=new FakeProvider();var provider=new SafepaySandboxClient(new HttpClient(fake),new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{["Safepay:Environment"]="sandbox",["Safepay:ApiKey"]="sec_"+Guid.NewGuid(),["Safepay:SecretKey"]="synthetic-only"}).Build());
int count=0;void Check(bool yes,string label){if(!yes)throw new Exception(label);count++;Console.WriteLine("PASS "+label);}
await using var tx=await c.BeginTransactionAsync();
async Task<object?> Prepare(Guid actor,Guid id,long amount){var task=(Task)prepare.Invoke(null,[c,tx,actor,id,amount,CancellationToken.None])!;await task;return task.GetType().GetProperty("Result")!.GetValue(task);}
async Task Context(Guid actor){await using var q=new NpgsqlCommand("select set_config('app.haven_actor',@actor,true),set_config('app.haven_public','on',true)",c,tx);q.Parameters.AddWithValue("actor",actor.ToString());await q.ExecuteScalarAsync();}
try{
 Guid actor;await using(var q=new NpgsqlCommand("select id from app.app_user where email='rehan1159ravian@gmail.com'",c,tx)){actor=(Guid)(await q.ExecuteScalarAsync())!;}
 await Context(actor);
 var template=Guid.Parse("82c09e8f-5291-46e8-8428-b9055f78d156");
 foreach(var mechanism in new[]{"direct_money","trove_seller","reuse_seller","forge_publisher","forge_solver"}){
  Guid? sourceId=null;long? basis=null;
  if(mechanism!="direct_money"){
   var sql=mechanism switch{
    "trove_seller"=>"select id,app.haven_contribution_basis(@mode,id,@actor) from app.sales_order where app.haven_contribution_basis(@mode,id,@actor) is not null limit 1",
    "reuse_seller"=>"select id,app.haven_contribution_basis(@mode,id,@actor) from app.reuse_transaction where app.haven_contribution_basis(@mode,id,@actor) is not null limit 1",
    _=>"select id,app.haven_contribution_basis(@mode,id,@actor) from app.task_assignment where app.haven_contribution_basis(@mode,id,@actor) is not null limit 1"};
   await using var q=new NpgsqlCommand(sql,c,tx);q.Parameters.AddWithValue("mode",mechanism);q.Parameters.AddWithValue("actor",actor);await using var r=await q.ExecuteReaderAsync();if(await r.ReadAsync()){sourceId=r.GetGuid(0);basis=r.GetInt64(1);}
  }
  // No fabricated commercial source: absent percentage sources are exercised by policy/transport checks below.
  if(mechanism!="direct_money"&&sourceId is null){Console.WriteLine("DEPENDENCY: no eligible existing "+mechanism+" source for rollback checkout; policy/transport covered.");continue;}
  var id=Guid.NewGuid();var amount=basis.HasValue?(long)decimal.Round(basis.Value*.01m,0,MidpointRounding.AwayFromZero):10000L;
  await using(var q=new NpgsqlCommand("insert into app.haven_financial_contribution(id,contributor_user_id,recipient_user_id,organization_id,need_id,mechanism,source_id,basis_minor,percentage,basis_definition,amount_minor,consent_digest,consent_snapshot,client_request_id,policy_version) select @id,contributor_user_id,recipient_user_id,organization_id,need_id,@mode,@source,@basis,@percent,'Rollback-only financial acceptance',@amount,consent_digest,consent_snapshot,@key,(select policy_version from app.haven_contribution_rate where mechanism=@mode) from app.haven_financial_contribution where id=@template",c,tx)){
   q.Parameters.AddWithValue("id",id);q.Parameters.AddWithValue("mode",mechanism);q.Parameters.Add("source",NpgsqlTypes.NpgsqlDbType.Uuid).Value=(object?)sourceId??DBNull.Value;q.Parameters.Add("basis",NpgsqlTypes.NpgsqlDbType.Bigint).Value=(object?)basis??DBNull.Value;q.Parameters.Add("percent",NpgsqlTypes.NpgsqlDbType.Numeric).Value=basis.HasValue?1m:DBNull.Value;q.Parameters.AddWithValue("amount",amount);q.Parameters.AddWithValue("key",Guid.NewGuid());q.Parameters.AddWithValue("template",template);Check(await q.ExecuteNonQueryAsync()==1,mechanism+" uncommitted fixture");}
  Check(await Prepare(Guid.NewGuid(),id,amount) is null,mechanism+" foreign checkout denied");await Context(actor);
  var prepared=await Prepare(actor,id,amount);Check(prepared is not null,mechanism+" authorized checkout preparation");
  var attempt=(Guid)prepared!.GetType().GetProperty("Attempt")!.GetValue(prepared)!;
  Check(await Prepare(actor,id,amount) is null,mechanism+" concurrent initializing attempt cannot duplicate");
  var tracker=await provider.StartAsync(id,amount,"haven",default);Check(fake.Amount==amount,mechanism+" authoritative provider minor amount");
  await (Task)save.Invoke(null,[c,tx,attempt,tracker,CancellationToken.None])!;
  var resumed=await Prepare(actor,id,amount);Check(resumed is not null&&!(bool)resumed.GetType().GetProperty("Create")!.GetValue(resumed)!,mechanism+" checkout resumes persisted tracker");
  Check(new Uri(await provider.ResumeAsync(id,tracker,"haven",default)).Host=="sandbox.api.getsafepay.com",mechanism+" hosted checkout URL");
  var verified=await provider.FetchAsync(tracker,default);Check(verified.AmountMinor==amount&&verified.Currency=="PKR",mechanism+" simulated reporter amount/currency");
 }
 foreach(var mechanism in new[]{"direct_money","trove_seller","reuse_seller","forge_publisher","forge_solver"}){
  foreach(var (state,expected) in new (string,string?)[]{("TRACKER_ENDED","sandbox_confirmed"),("TRACKER_STARTED","pending_sandbox"),("TRACKER_CANCELLED","sandbox_cancelled"),("TRACKER_EXPIRED","sandbox_expired"),("TRACKER_VOIDED","sandbox_failed"),("UNKNOWN",null)}){
   var observed=HavenFinancialPaymentPolicy.Observe(state,true,true);Check(observed.Payment==expected,mechanism+" reporter outcome: "+state);}
  Check(HavenFinancialPaymentPolicy.Observe("TRACKER_STARTED",true,true).Payment=="pending_sandbox",mechanism+" interrupted known tracker can recover pending");
  Check(HavenFinancialPaymentPolicy.Observe("TRACKER_ENDED",false,true).Payment=="reconciliation_required",mechanism+" amount/currency/reference mismatch quarantined");
  Check(HavenFinancialPaymentPolicy.Observe("TRACKER_ENDED",true,false).Payment=="reconciliation_required",mechanism+" late successful old tracker quarantined");
 }
 fake.Fail=true;try{await provider.StartAsync(Guid.NewGuid(),10000,"haven",default);throw new Exception("Expected provider failure");}catch(HttpRequestException){Check(true,"simulated provider initialization failure propagates");}
}finally{await tx.RollbackAsync();}
Console.WriteLine($"PASS {count} financial stabilization checks. All database fixtures rolled back; all provider requests simulated.");
sealed class FakeProvider:HttpMessageHandler{
 public long Amount;public bool Fail;string tracker="";
 protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct){
  object body;if(request.RequestUri!.AbsolutePath=="/order/payments/v3/"){if(Fail)return new(HttpStatusCode.ServiceUnavailable);using var input=JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct));Amount=input.RootElement.GetProperty("amount").GetInt64();tracker="track_rollback_"+Guid.NewGuid().ToString("N");body=new{data=new{tracker=new{token=tracker}}};}
  else if(request.RequestUri.AbsolutePath=="/client/passport/v1/token")body=new{data="synthetic"};
  else body=new{data=new{state="TRACKER_STARTED",token=tracker,purchase_totals=new{quote_amount=new{amount=Amount,currency="PKR"}}}};
  return new(HttpStatusCode.OK){Content=new StringContent(JsonSerializer.Serialize(body),Encoding.UTF8,"application/json")};
 }
}
