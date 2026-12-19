using Conflumix.Api;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Microsoft.AspNetCore.Http;
var count=0;
void Check(bool ok,string label){if(!ok)throw new Exception(label);count++;}
Check(!HavenWorkspaceScope.Valid("trove' OR true"),"Reject unknown workspace");
Check(HavenWorkspaceScope.Home("community")=="/account/reuse/listings/haven","Community route");
Check(HavenWorkspaceScope.Home("forge_solver").StartsWith("/dashboard/tasks/solver/"),"Solver route");
foreach(var scope in new[]{"trove","reuse","community","forge_publisher","forge_solver","donor"}){
 Check(HavenWorkspaceScope.Money(scope).Contains("f.contributor_user_id=@actor"),scope+" contributor predicate");
 Check(HavenWorkspaceScope.Claims(scope).Contains("c.source_owner_user_id=@actor"),scope+" source owner");
}
Check(HavenWorkspaceScope.FinancialHome("direct_money","trove",true)=="/dashboard/new-products/haven","TROVE direct payment return");
Check(HavenWorkspaceScope.FinancialHome("trove_seller",null,true)=="/dashboard/new-products/haven","TROVE percentage payment return");
Check(HavenWorkspaceScope.FinancialHome("direct_money","https://evil.invalid",true)=="/account/donations/contributions","Payment return rejects arbitrary destination");
Check(HavenWorkspaceScope.FinancialHome("trove_seller","trove",false)=="/dashboard/donations/contributions","Recipient payment return stays in Studio");
var http=new DefaultHttpContext();http.Request.QueryString=new("?status=pending&sourceId=11111111-1111-1111-1111-111111111111&mechanism=physical_donation");
using(var q=new NpgsqlCommand("SELECT * FROM app.donation_claim c WHERE c.source_owner_user_id=@actor ORDER BY c.id")){
 Check(HavenWorkspaceScope.ApplyFilters(q,http,"c.status","c.resource_id","'physical_donation'"),"Typed filters");Check(q.Parameters.Count==3,"All filters parameterized");Check(!q.CommandText.Contains("11111111"),"No interpolated filter values");}
http.Request.QueryString=new("?sourceId=invalid");using(var q=new NpgsqlCommand("SELECT 1 ORDER BY 1"))Check(!HavenWorkspaceScope.ApplyFilters(q,http,"c.status","c.id","c.mode"),"Invalid source rejected");
var cfg=new ConfigurationBuilder().AddUserSecrets("358379f0-303c-4c1f-93b2-43f9d9d8cb9e").Build();var connection=new NpgsqlConnectionStringBuilder(cfg.GetConnectionString("Conflumix")){Port=6543,Pooling=false,MaxAutoPrepare=0};
await using var db=new NpgsqlConnection(connection.ConnectionString);await db.OpenAsync();await using var tx=await db.BeginTransactionAsync();
await using(var ro=new NpgsqlCommand("SET TRANSACTION READ ONLY",db,tx))await ro.ExecuteNonQueryAsync();
var actor=Guid.NewGuid();
foreach(var(scope,expected)in new[]{("trove",2),("reuse",2),("forge_publisher",2),("forge_solver",2),("donor",1),("community",0)}){
 var sql="""
 SELECT count(*) FROM (VALUES
 (@actor,'trove_seller','{}'::jsonb),(@actor,'reuse_seller','{}'::jsonb),(@actor,'forge_publisher','{}'::jsonb),(@actor,'forge_solver','{}'::jsonb),
 (@actor,'direct_money','{"workspace":"trove"}'::jsonb),(@actor,'direct_money','{"workspace":"reuse"}'::jsonb),
 (@actor,'direct_money','{"workspace":"forge_publisher"}'::jsonb),(@actor,'direct_money','{"workspace":"forge_solver"}'::jsonb),(@actor,'direct_money','{}'::jsonb),
 (@other,'trove_seller','{}'::jsonb),(@other,'direct_money','{"workspace":"trove"}'::jsonb)
 ) f(contributor_user_id,mechanism,consent_snapshot) WHERE
 """+" "+HavenWorkspaceScope.Money(scope);
 await using var q=new NpgsqlCommand(sql,db,tx);q.Parameters.AddWithValue("actor",actor);q.Parameters.AddWithValue("other",Guid.NewGuid());Check((long)(await q.ExecuteScalarAsync())! == expected,scope+" SQL source/role isolation");
}
await using(var context=new NpgsqlCommand("SELECT set_config('app.haven_public','on',true)",db,tx))await context.ExecuteScalarAsync();
Guid organization,owner;await using(var pick=new NpgsqlCommand("SELECT organization_id,requester_user_id FROM app.donation_need WHERE status='published' AND app.haven_public_organization_eligible(organization_id) LIMIT 1",db,tx)){await using var reader=await pick.ExecuteReaderAsync();if(!await reader.ReadAsync())throw new Exception("Need fixture dependency");organization=reader.GetGuid(0);owner=reader.GetGuid(1);}
await using(var context=new NpgsqlCommand("SELECT set_config('app.haven_actor',@actor,true)",db,tx)){context.Parameters.AddWithValue("actor",owner.ToString());await context.ExecuteScalarAsync();}
foreach(var(scope,expected)in new[]{("organization",1),("trove",1)}){
 var sql="""
 SELECT count(*) FROM (VALUES
 (@actor,@other,@other,'trove_seller','{}'::jsonb),
 (@other,@actor,@org,'direct_money','{}'::jsonb),
 (@other,@actor,@other,'direct_money','{}'::jsonb)
 )f(contributor_user_id,recipient_user_id,organization_id,mechanism,consent_snapshot) WHERE
 """+" "+HavenWorkspaceScope.Money(scope);
 await using var q=new NpgsqlCommand(sql,db,tx);q.Parameters.AddWithValue("actor",owner);q.Parameters.AddWithValue("other",Guid.NewGuid());q.Parameters.AddWithValue("org",organization);Check((long)(await q.ExecuteScalarAsync())! ==expected,"Dual-role "+scope+" excludes opposite role and unrelated organization");
}
await tx.RollbackAsync();
// Verify PostgreSQL source-row lock exclusion using existing records without modifying them.
await using(var first=await db.BeginTransactionAsync()){
 Guid listing;await using(var row=new NpgsqlCommand("SELECT id FROM app.reuse_listing WHERE status='active' AND quantity>0 ORDER BY id LIMIT 1 FOR UPDATE NOWAIT",db,first)){listing=(Guid)(await row.ExecuteScalarAsync())!;}
 await using var secondConnection=new NpgsqlConnection(connection.ConnectionString);await secondConnection.OpenAsync();await using var second=await secondConnection.BeginTransactionAsync();var excluded=false;
 try{await using var competing=new NpgsqlCommand("SELECT id FROM app.reuse_listing WHERE id=@id FOR UPDATE NOWAIT",secondConnection,second);competing.Parameters.AddWithValue("id",listing);await competing.ExecuteScalarAsync();}catch(PostgresException e)when(e.SqlState=="55P03"){excluded=true;}
 Check(excluded,"Concurrent source-row lock excluded without data mutation");await second.RollbackAsync();await first.RollbackAsync();
 await using var released=await secondConnection.BeginTransactionAsync();await using var reacquire=new NpgsqlCommand("SELECT id FROM app.reuse_listing WHERE id=@id FOR UPDATE NOWAIT",secondConnection,released);reacquire.Parameters.AddWithValue("id",listing);Check(await reacquire.ExecuteScalarAsync() is Guid,"Source-row lock released after rollback");await released.RollbackAsync();
}
Check(HavenWorkspaceScope.Sponsors("reuse")=="false","Professional seller workspace excludes independent sponsor purchases");
Check(HavenWorkspaceScope.FinancialHome("reuse_seller",null,true)=="/dashboard/reuse/haven","Professional percentage return");
Check(HavenWorkspaceScope.FinancialHome("direct_money","reuse",true)=="/dashboard/reuse/haven","Professional direct-money return");
Console.WriteLine($"PASS {count} workspace route, predicate, typed-filter and read-only PostgreSQL classification checks.");
