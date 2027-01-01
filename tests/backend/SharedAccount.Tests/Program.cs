using Conflumix.Api;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Primitives;
using Npgsql;
using NpgsqlTypes;

if(args.Contains("--read-database")){await AccountReadAcceptance.Run();return;}
if(args.Contains("--connection-mode-probe")){await ConnectionModeProbe.Run();return;}
if(args.Contains("--pool-reuse-probe")){await TransactionReuseProbe.Run(args.Contains("--skip-client-reset"));return;}
if(args.Contains("--analytics-system")){await SystemAnalyticsAcceptance.Run(args.Contains("--matching-only"));return;}

var checks=0;
void Check(bool condition,string label){if(!condition)throw new Exception(label);checks++;Console.WriteLine("PASS "+label);}
var pool=DatabaseConnectionPolicy.Options("Host=example.invalid;Username=runtime;Password=placeholder");
Check(pool.MaxPoolSize==4,"Default API pool stays below hosted15-session budget");
Check(DatabaseConnectionPolicy.Options("Host=example.invalid;MaxPoolSize=2").MaxPoolSize==2,"Explicit lower pool limit preserved");
Check(DatabaseConnectionPolicy.Options("Host=example.invalid;Minimum Pool Size=20").MinPoolSize==4,"Minimum cannot reserve beyond process budget");
Check(DatabaseConnectionPolicy.CapacityFailure(new PostgresException("EMAXCONNSESSION","FATAL","FATAL","XX000")),"Hosted session exhaustion is a service failure");
Check(!DatabaseConnectionPolicy.CapacityFailure(new PostgresException("Different database error","ERROR","ERROR","XX000")),"Unrelated database errors are not hidden as capacity failures");
Check(DatabaseConnectionPolicy.TransportFailure(new NpgsqlException("Connection handshake deadline",new TaskCanceledException())),"Wrapped handshake deadline is unavailable, not an unexpected server error");
Check(DatabaseConnectionPolicy.TransportFailure(new NpgsqlException("Connection reset",new IOException())),"Transport reset remains a transient failure");
Check(!DatabaseConnectionPolicy.TransportFailure(new PostgresException("Permission denied","ERROR","ERROR","42501")),"Permission failure is not hidden as a transient connection issue");
Check(!DatabaseConnectionPolicy.TransportFailure(new NpgsqlException("Certificate validation failed",new System.Security.Authentication.AuthenticationException())),"Certificate validation is never bypassed or blindly retried");
Check(PublicModeInsightsEndpoints.Valid("reuse",new QueryCollection()),"Public Insights accepts default scope");
var transactionPool=DatabaseConnectionPolicy.Options("Host=aws-0.example.pooler.supabase.com;Port=5432;SSL Mode=VerifyFull;Max Auto Prepare=10;No Reset On Close=true",4,true);
Check(transactionPool.Port==6543&&transactionPool.MaxPoolSize==4,"Transaction pool retains bounded client budget");
Check(transactionPool.SslMode==SslMode.VerifyFull,"Transaction pool preserves TLS verification mode");
Check(transactionPool.MaxAutoPrepare==0&&!transactionPool.Multiplexing&&transactionPool.NoResetOnClose,"Transaction compatibility omits unsupported driver session-reset batch");
try{DatabaseConnectionPolicy.Options("Host=localhost",4,true);throw new Exception("Unexpected host redirected");}catch(ArgumentException){Check(true,"Transaction mode refuses unrelated database hosts");}
Check(!PublicModeInsightsEndpoints.Valid("donations",new QueryCollection(new Dictionary<string,StringValues>{{"range","custom"},{"start","2026-12-20"},{"end","2026-12-19"}})),"Public Insights rejects reversed dates");
Check(!PublicModeInsightsEndpoints.Valid("reuse",new QueryCollection(new Dictionary<string,StringValues>{{"minPrice","10"},{"maxPrice","1"}})),"Public Insights rejects inverted price bounds");
Check(!PublicModeInsightsEndpoints.Valid("donations",new QueryCollection(new Dictionary<string,StringValues>{{"actor","other-user"}})),"Public Insights cannot request an actor or private scope");
AccountHistoryEndpoints.Filters? Parse(params (string,string)[] entries)=>AccountHistoryEndpoints.Parse(new QueryCollection(entries.ToDictionary(x=>x.Item1,x=>new StringValues(x.Item2))));
Check(Parse() is {Page:1,PageSize:20,From:null,Until:null},"Lifetime defaults have no date cutoff");
foreach(var (key,value) in new[]{("page","0"),("page","10001"),("pageSize","51"),("pageSize","garbage"),("mode","other"),("direction","balance"),("tab","arbitrary"),("from","2026-02-30"),("unknown","x")})
    Check(Parse((key,value)) is null,"Reject invalid "+key+"="+value);
Check(Parse(("from","2026-12-20"),("to","2026-12-19")) is null,"Reject reversed dates");
var date=Parse(("from","2026-12-18"),("to","2026-12-18"));
Check(date?.From==new DateTime(2026,12,17,19,0,0,DateTimeKind.Utc)&&date.Until==date.From.Value.AddDays(1),"Pakistan dates use inclusive local day and exclusive UTC upper bound");
var valid=new AccountProfileEndpoints.ProfileInput("Account User","Public name","Optional bio","+923001234567","Karachi",false,"123:456");
foreach(var theme in new[]{"light","dark","system"})Check(AccountProfileEndpoints.ValidAppearance(theme),"Shared appearance accepts "+theme);
foreach(var theme in new string?[]{null,"","Dark","auto","dark; DROP TABLE app.user_setting"})Check(!AccountProfileEndpoints.ValidAppearance(theme),"Shared appearance rejects unsupported value");
Check(AccountProfileEndpoints.Validate(valid).Count==0,"Valid shared profile accepted");
Check(AccountProfileEndpoints.Validate(valid with{FullName=""}).ContainsKey("fullName"),"Empty required name rejected");
Check(AccountProfileEndpoints.Validate(valid with{DisplayName=new string('a',81)}).ContainsKey("displayName"),"Display name database boundary enforced");
Check(AccountProfileEndpoints.Validate(valid with{Phone="javascript:alert(1)"}).ContainsKey("phone"),"Invalid phone rejected");
Check(AccountProfileEndpoints.Validate(valid with{Version=null}).ContainsKey("version"),"Stale-write token required");
Check(AccountProfileEndpoints.Validate(valid with{Bio="",Phone="",Locality=""}).Count==0,"Optional private fields may remain empty");
var png=Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAIAAAACCAIAAAD91JpzAAAAEklEQVR4nGNkSElhYGBgYgADAAkmAMwSga5sAAAAAElFTkSuQmCC");
Check(ProfilePhotoRules.Valid(png,"image/png"),"Valid PNG raster container accepted");
// A malformed CRC must be rejected even when a file has the expected PNG header.
png[29]^=1;Check(!ProfilePhotoRules.Valid(png,"image/png"),"Corrupt PNG container rejected");
Check(!ProfilePhotoRules.Valid("<svg onload='alert(1)'/>"u8.ToArray(),"image/svg+xml"),"Active SVG content rejected");
Check(!ProfilePhotoRules.Valid(new byte[5242881],"image/png"),"Oversize photograph rejected before parsing");
var storageFactory=typeof(HavenOrganizationEndpoints).GetMethod("Storage",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic)!;
var storageSettings=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{
    ["Supabase:Url"]="https://storage.example.invalid",["Supabase:SecretKey"]="sb_secret_test_placeholder"
}).Build();
var imagePath="00000000-0000-0000-0000-000000000001/00000000-0000-0000-0000-000000000002";
HttpRequestMessage? Storage(string bucket,string? path=null)=>(HttpRequestMessage?)storageFactory.Invoke(null,[storageSettings,HttpMethod.Get,path??imagePath,bucket]);
foreach(var bucket in new[]{"haven-organization-documents","haven-need-documents","haven-resource-media"}){
    using var request=Storage(bucket);Check(request?.RequestUri?.AbsolutePath=="/storage/v1/object/"+bucket+"/"+imagePath,"Authorized HAVEN storage request: "+bucket);
}
using(var rejected=Storage("unrelated-private-bucket"))Check(rejected is null,"Unknown private storage bucket remains rejected");
using(var rejected=Storage("haven-resource-media","../private/document"))Check(rejected is null,"Resource photos retain object-path traversal rejection");
if(args.Contains("--database")){
 var config=new ConfigurationBuilder().AddUserSecrets("358379f0-303c-4c1f-93b2-43f9d9d8cb9e").AddEnvironmentVariables().Build();
 Check(config["Supabase:Url"]?.Contains("ddjwwkhvtcmuwkjjukbk")==true,"Configured approved Supabase project");
 await using var c=new NpgsqlConnection(config.GetConnectionString("Conflumix"));await c.OpenAsync();
 await using var tx=await c.BeginTransactionAsync();
 await using(var guard=new NpgsqlCommand("SET TRANSACTION READ ONLY; SELECT set_config('app.haven_actor',@actor,true)",c,tx)){
  guard.Parameters.AddWithValue("actor",Guid.Empty.ToString());await guard.ExecuteNonQueryAsync();}
 foreach(var (name,source) in new[]{("private profile",AccountProfileEndpoints.PrivateSql),("activity",AccountReadModels.Activity),("transactions",AccountReadModels.Transactions),("reviews",AccountReadModels.Reviews),("pending reviews",AccountReadModels.PendingReviews),("role-aware reviews",AccountReviewReadModels.Reviews),("role-aware pending reviews",AccountReviewReadModels.Pending),("summary",AccountHistoryEndpoints.SummarySql)}){
  await using var q=new NpgsqlCommand("EXPLAIN "+(name=="summary"?source:"SELECT * FROM ("+source+") source LIMIT 1"),c,tx);q.Parameters.AddWithValue("actor",Guid.Empty);
  await using var r=await q.ExecuteReaderAsync();while(await r.ReadAsync()){}Check(true,"Read-only hosted SQL plan: "+name);
 }
 const string fixtures="""
     SELECT * FROM (VALUES
       ('trove','PKR','outgoing','purchase',100.25::numeric,'completed','sandbox_confirmed',100.25::numeric,10.10::numeric),
       ('reuse','PKR','incoming','sale',200.50::numeric,'completed','offline_recorded',200.50::numeric,20.20::numeric),
       ('forge','PKR','outgoing','task_payment',50.75::numeric,'completed','not_requested',0::numeric,0::numeric),
       ('trove','PKR','outgoing','purchase',999::numeric,'cancelled','not_collected',0::numeric,0::numeric)
     ) t(mode,currency,direction,kind,amount,business_status,payment_status,payment_amount,refunded)
     """;
 var fixtureSql=AccountHistoryEndpoints.SummarySql.Replace("WITH transactions AS ("+AccountReadModels.Transactions+")", "WITH transactions AS ("+fixtures+")");
 Check(fixtureSql!=AccountHistoryEndpoints.SummarySql,"Controlled inline financial fixture replaces only the summary source");
 await using(var q=new NpgsqlCommand(fixtureSql,c,tx)){
  q.Parameters.AddWithValue("actor",Guid.Empty);using var result=System.Text.Json.JsonDocument.Parse((string)(await q.ExecuteScalarAsync())!);
  var f=result.RootElement.GetProperty("financial")[0];
  foreach(var (key,value) in new[]{("confirmedOutgoing",100.25m),("recordedIncoming",200.50m),("recordedRefunds",30.30m),("pendingOutgoing",50.75m),("purchaseValue",100.25m),("completedSalesValue",200.50m),("agreedCompensation",50.75m),("sandboxConfirmed",100.25m)})
   Check(f.GetProperty(key).GetDecimal()==value,"Exact SQL financial reconciliation: "+key);
  Check(f.GetProperty("transactionCount").GetInt32()==4,"Cancelled record retained without adding it to purchase or confirmed-payment totals");
 }
 await using(var q=new NpgsqlCommand("SELECT NOT has_table_privilege('anon','app.user_profile','SELECT') AND NOT has_table_privilege('authenticated','app.user_profile','SELECT') AND NOT has_table_privilege('anon','app.payment','SELECT') AND NOT has_table_privilege('authenticated','app.payment','SELECT')",c,tx))
  Check(await q.ExecuteScalarAsync() is true,"Browser roles cannot SELECT private profiles or payments");
 await using(var q=new NpgsqlCommand("SELECT has_column_privilege(current_user,'app.user_profile','full_name','UPDATE') AND has_column_privilege(current_user,'app.user_profile','avatar_asset_id','UPDATE') AND has_column_privilege(current_user,'app.user_setting','public_profile_enabled','UPDATE') AND has_column_privilege(current_user,'app.user_address','line1','UPDATE')",c,tx))
  Check(await q.ExecuteScalarAsync() is true,"Existing runtime privileges cover profile, photo reference, visibility and saved-address updates");
 const string publicationFixtures="""
     WITH events(id,mode,kind,status) AS (VALUES
       ('creation','haven','need_created','published'),
       ('publication','haven','need_status_changed','published'),
       ('republication','haven','need_status_changed','published'),
       ('edit','haven','need_edited','published'),
       ('draft','haven','need_created','draft'),
       ('closure','haven','need_status_changed','closed'),
       ('review','haven','review_submitted','published'),
       ('other-mode','forge','need_created','published'))
     SELECT coalesce(jsonb_agg(id ORDER BY id),'[]'::jsonb)::text FROM events WHERE true
     """;
 await using(var q=new NpgsqlCommand(publicationFixtures+" "+AccountHistoryEndpoints.PublishedNeedFilter,c,tx)){
  using var rows=System.Text.Json.JsonDocument.Parse((string)(await q.ExecuteScalarAsync())!);
  Check(rows.RootElement.EnumerateArray().Select(x=>x.GetString()).SequenceEqual(new[]{"creation","publication","republication"}),"Needs published filter includes real publication events and excludes edits/drafts/closures/reviews/other modes");
 }
 await ReviewProjectionChecks.Run(c,tx,Check);
 await tx.RollbackAsync();
}
var csvCell=typeof(TroveTransferEndpoints).GetMethod("CsvCell",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic)!;
foreach(var text in new[]{"=1+1","  =1+1","\n@SUM(A1)","\t+1","\r-1"})
    Check(((string)csvCell.Invoke(null,[text])!).StartsWith("\"'",StringComparison.Ordinal),"CSV formula-like values escaped including leading whitespace");
Check((string)csvCell.Invoke(null,["ordinary product"])! == "\"ordinary product\"","Ordinary CSV values preserved");
Console.WriteLine($"{checks} shared account checks passed. Authenticated HTTP/isolation writes were not executed.");
