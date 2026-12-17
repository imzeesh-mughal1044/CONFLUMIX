using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Npgsql;

// Authorized bounded integration test. No credentials are printed. Only technical
// notifications are inserted; exact-key cleanup is performed by the maintainer MCP.
// Mark All deliberately acknowledges existing demo-account unread history too.
var demo=Environment.GetEnvironmentVariable("CONFLUMIX_DEMO_DIR") ?? throw new Exception("Set CONFLUMIX_DEMO_DIR.");
var api=Environment.GetEnvironmentVariable("CONFLUMIX_API_BASE") ?? "http://localhost:5000";
var env=File.ReadAllLines(Path.Combine(demo,".env")).Where(x=>!string.IsNullOrWhiteSpace(x)&&!x.StartsWith('#')&&x.Contains('='))
    .Select(x=>x.Split('=',2)).ToDictionary(x=>x[0].Trim(),x=>x[1].Trim());
var otherConfig=JsonDocument.Parse(File.ReadAllText(Path.Combine(demo,"relay","credentials.local.json"))).RootElement;
var config=new ConfigurationBuilder().AddUserSecrets("358379f0-303c-4c1f-93b2-43f9d9d8cb9e").AddEnvironmentVariables().Build();
var source=NpgsqlDataSource.Create(config.GetConnectionString("Conflumix") ?? throw new Exception("Missing configured DB."));
var a=await Login(env["DEMO_EMAIL"],env["DEMO_PASSWORD"]);
var b=await Login(otherConfig.GetProperty("DEMO_EMAIL").GetString()!,otherConfig.GetProperty("DEMO_PASSWORD").GetString()!);
var account=Guid.Parse((await Get(a,"/api/auth/me")).GetProperty("accountId").GetString()!);
var other=Guid.Parse((await Get(b,"/api/auth/me")).GetProperty("accountId").GetString()!);
Check(account!=other,"Two independent recipients");
var before=await State(account); var otherBefore=await State(other);
var beforeUnread=before.Count(x=>x.Value.Read is null);
var ids=Enumerable.Range(1,65).Select(i=>Guid.Parse($"a1a11700-0000-4000-8000-{i:000000000000}")).ToArray();
for(var i=0;i<ids.Length;i++)await Insert(ids[i],account,i%2==0?"forge":"haven",$"page-{i}");
var foreign=Guid.Parse("a1a11700-0000-4000-8000-000000000090");await Insert(foreign,other,"forge","foreign");
otherBefore=await State(other);
var page1=await Get(a,"/api/notifications?pageSize=30");var page2=await Get(a,"/api/notifications?pageSize=30&page=2");var page3=await Get(a,"/api/notifications?pageSize=30&page=3");
Check(page1.GetProperty("items").GetArrayLength()==30&&page2.GetProperty("items").GetArrayLength()==30&&page3.GetProperty("items").GetArrayLength()>0,"More than two pages");
Check((await Get(a,"/api/notifications?mode=haven&pageSize=30")).GetProperty("total").GetInt64()>=32,"Mode-filtered history");
Check(!(await State(account)).ContainsKey(foreign),"Other recipient is excluded");
using(var denied=await b.PostAsync($"/api/notifications/{ids[0]}/read",null))Check(denied.StatusCode==HttpStatusCode.NotFound,"Other-recipient update returns 404");
// Keep a producer transaction open before the read-all snapshot. Its later insert
// gets transaction-start created_at, so timestamp filtering alone would be unsafe.
await using var producer=await source.OpenConnectionAsync();await using var producing=await producer.BeginTransactionAsync();
await using(var started=new NpgsqlCommand("SELECT now()",producer,producing))await started.ExecuteScalarAsync();
await using var blocker=await source.OpenConnectionAsync();await using var blocking=await blocker.BeginTransactionAsync();
await using(var hold=new NpgsqlCommand("SELECT id FROM app.notification WHERE id=@id FOR UPDATE",blocker,blocking)){
 hold.Parameters.AddWithValue("id",ids[0]);await hold.ExecuteScalarAsync();
}
var request=a.PostAsync("/api/notifications/read-all?mode=haven&page=2",null);
var locked=false;
for(var attempt=0;attempt<100;attempt++){
 await using var probe=source.CreateCommand("SELECT EXISTS(SELECT 1 FROM pg_stat_activity WHERE pid<>pg_backend_pid() AND usename=current_user AND query LIKE '%WITH boundary AS MATERIALIZED%' AND wait_event_type='Lock')");
 if((bool)(await probe.ExecuteScalarAsync())!){locked=true;break;}await Task.Delay(100);
}
Check(locked,"Read-all acquired its snapshot and is waiting on an existing row");
var late=Guid.Parse("a1a11700-0000-4000-8000-000000000091");
await Insert(late,account,"forge","late-old-transaction",producer,producing);await producing.CommitAsync();
var newer=Guid.Parse("a1a11700-0000-4000-8000-000000000092");await Insert(newer,account,"forge","late-new-transaction");
await blocking.RollbackAsync();
using var response=await request;Check(response.IsSuccessStatusCode,"Read-all succeeded");
var result=JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
Check(result.GetProperty("updated").GetInt64()==65+beforeUnread,"Every existing unread row across pages/modes changed");
var cutoff=result.GetProperty("cutoff").GetDateTime();
var after=await State(account);
foreach(var id in ids)Check(after[id].Read==cutoff&&after[id].Seen==cutoff,"Fixture timestamps use server cutoff");
foreach(var pair in before.Where(x=>x.Value.Read is not null))Check(after[pair.Key]==pair.Value,"Existing read timestamps preserved");
Check(after[late].Read is null&&after[late].Seen is null&&after[newer].Read is null&&after[newer].Seen is null,"Both concurrent arrivals remain unread and unseen");
await using(var old=source.CreateCommand("SELECT created_at<=@cutoff FROM app.notification WHERE id=@id")){
 old.Parameters.AddWithValue("cutoff",cutoff);old.Parameters.AddWithValue("id",late);Check((bool)(await old.ExecuteScalarAsync())!,"Late commit has an older created_at: snapshot exclusion verified");
}
Check((await State(other)).OrderBy(x=>x.Key).SequenceEqual(otherBefore.OrderBy(x=>x.Key)),"Other recipient is unchanged");
var counts=await Get(a,"/api/notifications/counts");Check(counts.GetProperty("unreadCount").GetInt64()==2&&counts.GetProperty("unseenCount").GetInt64()==2,"Authoritative counts retain only new arrivals");
using var signedInAgain=await Login(env["DEMO_EMAIL"],env["DEMO_PASSWORD"]);
Check((await Get(signedInAgain,"/api/notifications/counts")).GetProperty("unreadCount").GetInt64()==2,"Persistence after reauthentication");
var pages=await Get(signedInAgain,"/api/notifications?page=3&pageSize=30");Check(pages.GetProperty("items").EnumerateArray().All(row=>row.GetProperty("readAt").ValueKind!=JsonValueKind.Null),"Older page persists read state");
Directory.CreateDirectory(".tmp");await File.WriteAllTextAsync(".tmp/read-all-other-before.json",JsonSerializer.Serialize(otherBefore.ToDictionary(x=>x.Key.ToString(),x=>new {read=x.Value.Read,seen=x.Value.Seen})));
Console.WriteLine($"PASS: {65+beforeUnread} existing unread notifications marked globally; 3-page/mode coverage; previous read timestamps retained; recipient isolation; 2 concurrent arrivals excluded (including an older transaction timestamp); persisted reauthentication and pagination. New arrivals remain for browser acceptance.");

void Check(bool condition,string message){if(!condition)throw new Exception("FAIL: "+message);}
async Task<HttpClient> Login(string email,string password){
 using var auth=new HttpClient();auth.DefaultRequestHeaders.Add("apikey",env["SUPABASE_PUBLISHABLE_KEY"]);
 using var response=await auth.PostAsJsonAsync(env["SUPABASE_URL"].TrimEnd('/')+"/auth/v1/token?grant_type=password",new{email,password});
 if(!response.IsSuccessStatusCode)throw new Exception("Authentication failed (credentials withheld).");
 var data=JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
 var client=new HttpClient{BaseAddress=new Uri(api),Timeout=TimeSpan.FromSeconds(60)};client.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",data.GetProperty("access_token").GetString());return client;
}
async Task<JsonElement> Get(HttpClient client,string path){using var response=await client.GetAsync(path);if(!response.IsSuccessStatusCode)throw new Exception($"GET {path}: {(int)response.StatusCode}");return JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;}
async Task<Dictionary<Guid,(DateTime? Read,DateTime? Seen)>> State(Guid recipient){
 await using var command=source.CreateCommand("SELECT id,read_at,seen_at FROM app.notification WHERE recipient_user_id=@recipient");command.Parameters.AddWithValue("recipient",recipient);
 await using var reader=await command.ExecuteReaderAsync();var values=new Dictionary<Guid,(DateTime?,DateTime?)>();
 while(await reader.ReadAsync())values.Add(reader.GetGuid(0),(reader.IsDBNull(1)?null:reader.GetDateTime(1),reader.IsDBNull(2)?null:reader.GetDateTime(2)));return values;
}
async Task Insert(Guid id,Guid recipient,string mode,string suffix,NpgsqlConnection? connection=null,NpgsqlTransaction? transaction=null){
 await using var command=connection is null?source.CreateCommand():connection.CreateCommand();if(connection is not null)command.Transaction=transaction;
 command.CommandText="INSERT INTO app.notification(id,recipient_user_id,type_code,title,body,entity_type,deep_link,mode,dedupe_key) VALUES(@id,@recipient,'proposal_received',@title,'Temporary technical acceptance fixture; guarded cleanup required.','task_proposal','/account/notifications',@mode,@key)";
 command.Parameters.AddWithValue("id",id);command.Parameters.AddWithValue("recipient",recipient);command.Parameters.AddWithValue("mode",mode);command.Parameters.AddWithValue("title","Read-all acceptance "+suffix);command.Parameters.AddWithValue("key","shared-read-all-20261217-"+suffix);await command.ExecuteNonQueryAsync();
}
