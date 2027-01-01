// Approved hosted acceptance with the real restricted login. All artificial rows
// stay inside rolled-back transactions; no business/user/payment/media writes.
using System.Text.Json;
using Npgsql;

var secretFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
    "Microsoft", "UserSecrets", "358379f0-303c-4c1f-93b2-43f9d9d8cb9e", "secrets.json");
using var secrets = JsonDocument.Parse(await File.ReadAllTextAsync(secretFile));
var original = secrets.RootElement.GetProperty("ConnectionStrings:Conflumix").GetString()!;
var options = new NpgsqlConnectionStringBuilder(original) { MaxPoolSize = 2, MinPoolSize = 0,
    NoResetOnClose = false, ApplicationName = "CONFLUMIX.Intelligence.RollbackAcceptance", MaxAutoPrepare = 0 };
await using var data = NpgsqlDataSource.Create(options.ConnectionString);
if (args.Contains("--verify-browser")) { await BrowserAcceptance.Verify(data); return; }
if (args.Contains("--canonical-attribution")) { await CanonicalAttribution.Run(data); return; }
var checks = new List<string>();
void Check(bool condition, string name) { if (!condition) throw new Exception(name); checks.Add(name); }
async Task<object?> Scalar(NpgsqlConnection c, NpgsqlTransaction? tx, string sql) {
    await using var cmd = new NpgsqlCommand(sql,c,tx);return await cmd.ExecuteScalarAsync();
}
await using var connection = await data.OpenConnectionAsync();
Check((string)(await Scalar(connection,null,"select current_user"))! == "conflumix_api_login", "Actual restricted runtime login");
Check((bool)(await Scalar(connection,null,"select not rolsuper and not rolbypassrls and not rolcreatedb and not rolcreaterole from pg_roles where rolname=current_user"))!, "Runtime role attributes remain restricted");
Check((bool)(await Scalar(connection,null,"select has_table_privilege(current_user,'app.marketplace_engagement_event','SELECT,INSERT') and not has_table_privilege(current_user,'app.marketplace_engagement_event','UPDATE') and not has_table_privilege(current_user,'app.marketplace_engagement_event','DELETE')"))!, "Only event SELECT/INSERT");
foreach(var role in new[]{"anon","authenticated","service_role","conflumix_app","conflumix_analytics"})
    Check(!(bool)(await Scalar(connection,null,$"select has_table_privilege('{role}','app.marketplace_engagement_event','SELECT,INSERT,UPDATE,DELETE')"))!,role+" denied event access");
var product = (Guid)(await Scalar(connection,null,"select id from app.product_listing where status='published' and published_at is not null limit 1"))!;
var fixtureId = Guid.NewGuid();var fixtureVisitor = "a:"+Guid.NewGuid();var bucket = DateTimeOffset.UtcNow.ToUnixTimeSeconds()/1800;
async Task<int> Insert(NpgsqlConnection c,NpgsqlTransaction tx,Guid id,string kind="impression",string entity="product",Guid? target=null,string source="search",Guid? impression=null) {
    await using var cmd = new NpgsqlCommand("""
        insert into app.marketplace_engagement_event(id,entity_type,entity_id,event_type,source,occurred_at,received_at,visitor_key,window_bucket,impression_id)
        values(@id,@entity,@target,@kind,@source,now(),now(),@visitor,@bucket,@impression) on conflict do nothing
        """,c,tx);
    cmd.Parameters.AddWithValue("id",id);cmd.Parameters.AddWithValue("entity",entity);cmd.Parameters.AddWithValue("target",target??product);
    cmd.Parameters.AddWithValue("kind",kind);cmd.Parameters.AddWithValue("source",source);cmd.Parameters.AddWithValue("visitor",fixtureVisitor);cmd.Parameters.AddWithValue("bucket",bucket);
    cmd.Parameters.AddWithValue("impression",NpgsqlTypes.NpgsqlDbType.Uuid).Value=impression is Guid v?v:DBNull.Value;
    return await cmd.ExecuteNonQueryAsync();
}
await using(var tx=await connection.BeginTransactionAsync()) {
    Check(await Insert(connection,tx,fixtureId)==1,"Restricted insert accepted in isolated rollback transaction");
    Check(await Insert(connection,tx,fixtureId)==0,"Retry-stable ID is idempotent");
    Check(await Insert(connection,tx,Guid.NewGuid())==0,"Visitor/entity/source/window deduplication");
    var click=Guid.NewGuid();Check(await Insert(connection,tx,click,"listing_click",impression:fixtureId)==1,"Qualified association persisted");
    bucket++;Check(await Insert(connection,tx,Guid.NewGuid(),"listing_click",impression:fixtureId)==0,"One associated click per impression across buckets");
    async Task Reject(Func<Task> action,string code,string label) {
        await tx.SaveAsync("negative_case");
        try {await action();throw new Exception("Unexpected acceptance: "+label);}
        catch(PostgresException e) when(e.SqlState==code) {checks.Add(label);await tx.RollbackAsync("negative_case");}
    }
    await Reject(async()=>{await Insert(connection,tx,Guid.NewGuid(),"purchase");},"23514","Invalid business event rejected by DB");
    await Reject(async()=>{await Insert(connection,tx,Guid.NewGuid(),entity:"unknown");},"23514","Invalid entity rejected by DB");
    await Reject(async()=>{await Insert(connection,tx,Guid.NewGuid(),source:"private-external-url");},"23514","Invalid source rejected by DB");
    await Reject(async()=>{await Insert(connection,tx,Guid.NewGuid(),target:Guid.NewGuid());},"23503","Unknown entity FK rejected");
    await Reject(async()=>{await Scalar(connection,tx,"update app.marketplace_engagement_event set source='other' where false");},"42501","Runtime event update denied");
    await Reject(async()=>{await Scalar(connection,tx,"delete from app.marketplace_engagement_event where false");},"42501","Runtime event deletion denied");
    await tx.RollbackAsync();
}
// Concurrent unique-key contenders block each other even across separate real
// runtime sessions. Rollback, rather than committing fixtures, leaves no smoke data.
await using(var first=await data.OpenConnectionAsync()) {
    await connection.CloseAsync(); // budget two actual sessions, never more.
    await using var second=await data.OpenConnectionAsync();
    await using var a=await first.BeginTransactionAsync();await using var b=await second.BeginTransactionAsync();
    bucket+=100;
    await Insert(first,a,Guid.NewGuid());
    var contender=Insert(second,b,Guid.NewGuid());
    await Task.Delay(250);Check(!contender.IsCompleted,"Concurrent window uniqueness serializes contenders");
    await a.RollbackAsync();Check(await contender==1,"Waiting contender proceeds after rollback");await b.RollbackAsync();
}
await connection.OpenAsync();
await using(var cmd=new NpgsqlCommand("select count(*) from app.marketplace_engagement_event where visitor_key=@visitor",connection)) {
    cmd.Parameters.AddWithValue("visitor",fixtureVisitor);Check((long)(await cmd.ExecuteScalarAsync())! ==0,"All artificial fixture events rolled back");
}
var result=new{passed=checks.Count,checks,fixtureRowsRemaining=0,actualRestrictedLogin=true};
Directory.CreateDirectory("tmp/intelligence-persistence");
await File.WriteAllTextAsync("tmp/intelligence-persistence/restricted-results.json",JsonSerializer.Serialize(result,new JsonSerializerOptions{WriteIndented=true}));
Console.WriteLine($"PASS: {checks.Count} real restricted-runtime rollback assertions; zero artificial events retained.");
