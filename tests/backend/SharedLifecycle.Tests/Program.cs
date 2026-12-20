using Npgsql;
using System.Data;
using System.Text.Json;

// Uses the same restricted connection as the API, never a migration/admin credential.
// No auth credentials or database connection strings are written to output.
var root = Environment.GetEnvironmentVariable("CONFLUMIX_TEST_REPO")??Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../../"));
var configuration = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
    "Microsoft", "UserSecrets", "358379f0-303c-4c1f-93b2-43f9d9d8cb9e", "secrets.json");
using var settings = JsonDocument.Parse(await File.ReadAllTextAsync(configuration));
var connectionString = settings.RootElement.GetProperty("ConnectionStrings:Conflumix").GetString();
if(Environment.GetEnvironmentVariable("CONFLUMIX_TEST_TRANSACTION_POOL")=="true")
{
    var options=new NpgsqlConnectionStringBuilder(connectionString);
    if(options.Host?.EndsWith(".pooler.supabase.com",StringComparison.OrdinalIgnoreCase)!=true||options.Port!=5432)throw new InvalidOperationException("Unexpected test endpoint.");
    options.Port=6543;options.MaxAutoPrepare=0;options.MaxPoolSize=4;options.MinPoolSize=0;options.NoResetOnClose=true;
    connectionString=options.ConnectionString;
}
async Task<NpgsqlConnection> Open()
{
    var c = new NpgsqlConnection(connectionString);
    await c.OpenAsync();
    await using var role = new NpgsqlCommand("SELECT current_user::text", c);
    if ((string?)await role.ExecuteScalarAsync() != "conflumix_api_login")
    { await c.DisposeAsync(); throw new InvalidOperationException("Tests require the existing restricted API login."); }
    return c;
}
async Task Exec(NpgsqlConnection c, NpgsqlTransaction tx, string sql)
{ await using var q = new NpgsqlCommand(sql, c, tx); await q.ExecuteNonQueryAsync(); }

if (args.Contains("--extended"))
{
    await ExtendedLifecycleTests.Run(Open, root);
    return;
}

await using var connection = await Open();
var sql = await File.ReadAllTextAsync(Path.Combine(root, "tests/integration/shared_lifecycle_rollback.sql"));
// MCP cannot SET this role. A normal login is used instead; no grants/memberships are changed.
sql = sql.Replace("SET LOCAL ROLE conflumix_api_login;", "");
try
{
    await using var q = new NpgsqlCommand(sql, connection) { CommandTimeout = 45 };
    await using var reader = await q.ExecuteReaderAsync();
    do { while (await reader.ReadAsync()) Console.WriteLine(reader.GetValue(0)); }
    while (await reader.NextResultAsync());
}
catch (PostgresException e)
{
    await using var rollback = new NpgsqlCommand("ROLLBACK", connection);
    await rollback.ExecuteNonQueryAsync();
    Console.Error.WriteLine($"FAIL rollback matrix: SQLSTATE {e.SqlState}: {e.MessageText}");
    Environment.ExitCode = 1; return;
}

// Real separate sessions and distinct guarded tables; no business rows are changed.
await using var one = await Open(); await using var two = await Open();
await using (var first = await one.BeginTransactionAsync())
await using (var second = await two.BeginTransactionAsync())
{
    await Exec(one, first, "UPDATE app.sales_order SET updated_at=updated_at WHERE false");
    await Exec(two, second, "SET LOCAL lock_timeout='500ms'");
    try
    {
        await Exec(two, second, "UPDATE app.reuse_listing SET updated_at=updated_at WHERE false");
        throw new Exception("Shared write fence failed to block a second session.");
    }
    catch (PostgresException e) when (e.SqlState == "55P03")
    { Console.WriteLine("PASS separate-session cross-table write fence: lock timeout 55P03"); }
    await second.RollbackAsync(); await first.RollbackAsync();
}
await using (var stale = await two.BeginTransactionAsync(IsolationLevel.RepeatableRead))
{
    await Exec(two, stale, "SELECT count(*) FROM app.acquisition_transition");
    await using (var writer = await one.BeginTransactionAsync())
    {
        await Exec(one, writer, "UPDATE app.sales_order SET updated_at=updated_at WHERE false");
        // Only the private fence revision changes; no business record is touched.
        await writer.CommitAsync();
    }
    try
    {
        await Exec(two, stale, "UPDATE app.reuse_listing SET updated_at=updated_at WHERE false");
        throw new Exception("Stale repeatable-read writer unexpectedly succeeded.");
    }
    catch (PostgresException e) when (e.SqlState == "40001")
    { Console.WriteLine("PASS stale repeatable-read write rejected: serialization failure 40001"); }
    await stale.RollbackAsync();
}
Console.WriteLine("PASS hosted lifecycle rollback matrix and separate-session fence checks. No authenticated HTTP acceptance claimed.");
