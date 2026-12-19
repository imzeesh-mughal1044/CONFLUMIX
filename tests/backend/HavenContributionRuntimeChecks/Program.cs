using Microsoft.Extensions.Configuration;
using Npgsql;
var configuration=new ConfigurationBuilder().AddUserSecrets("358379f0-303c-4c1f-93b2-43f9d9d8cb9e").Build();
var connection=new NpgsqlConnectionStringBuilder(configuration.GetConnectionString("Conflumix")){MaxPoolSize=2,ApplicationName="haven-task2-runtime-checks"};
if(args.Contains("--transaction-pool"))connection.Port=6543;
await using var db=new NpgsqlConnection(connection.ConnectionString);await db.OpenAsync();
await using var tx=await db.BeginTransactionAsync();
try{
 await using(var role=new NpgsqlCommand("SELECT pg_has_role(current_user,'conflumix_app','USAGE') AND NOT rolsuper AND NOT rolbypassrls FROM pg_roles WHERE rolname=current_user",db,tx))if(await role.ExecuteScalarAsync() is not true)throw new Exception("Test requires a restricted member of the application role, without superuser or RLS bypass.");
 await using(var context=new NpgsqlCommand("SELECT set_config('app.haven_public','on',true)",db,tx))await context.ExecuteScalarAsync();
 var sql=await File.ReadAllTextAsync("tests/integration/haven_claims_rollback.sql");await using var checks=new NpgsqlCommand(sql,db,tx){CommandTimeout=90};await checks.ExecuteNonQueryAsync();
 Console.WriteLine("PASS: restricted application role: pending/no reservation, unauthorized review, exact partial allocation, release once, real reviewer history, financial intent isolation, immutable amount FK and confirmation, unchanged received quantities. All fixtures rolled back.");
}finally{await tx.RollbackAsync();}
