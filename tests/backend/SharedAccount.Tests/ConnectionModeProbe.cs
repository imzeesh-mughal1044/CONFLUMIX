using Npgsql;
using System.Text.Json;

internal static class ConnectionModeProbe
{
    internal static async Task Run()
    {
        var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Microsoft","UserSecrets","358379f0-303c-4c1f-93b2-43f9d9d8cb9e","secrets.json");
        using var secrets=JsonDocument.Parse(await File.ReadAllTextAsync(path));
        var options=new NpgsqlConnectionStringBuilder(secrets.RootElement.GetProperty("ConnectionStrings:Conflumix").GetString());
        if(options.Host?.EndsWith(".pooler.supabase.com",StringComparison.OrdinalIgnoreCase)!=true||options.Port!=5432)throw new InvalidOperationException("Not the expected existing Supabase pooler; no configuration changed.");
        options.Port=6543;options.Pooling=false;options.Timeout=15;options.CommandTimeout=10;
        await using var connection=new NpgsqlConnection(options.ConnectionString);await connection.OpenAsync();
        await using(var query=new NpgsqlCommand("SELECT current_user",connection))
            if((string)(await query.ExecuteScalarAsync())! != "conflumix_api_login")throw new InvalidOperationException("Unexpected role; stop.");
        await using(var tx=await connection.BeginTransactionAsync()){
            await using var query=new NpgsqlCommand("SELECT set_config('app.lifecycle_actor',@actor,true),pg_try_advisory_xact_lock(1987462031)",connection,tx);query.Parameters.AddWithValue("actor",Guid.Empty.ToString());
            await using(var reader=await query.ExecuteReaderAsync()){await reader.ReadAsync();if(!reader.GetBoolean(1))throw new InvalidOperationException("Diagnostic lock unavailable.");}
            await tx.CommitAsync();
        }
        await using(var query=new NpgsqlCommand("SELECT coalesce(current_setting('app.lifecycle_actor',true),'')=''",connection))
            if(await query.ExecuteScalarAsync() is not true)throw new InvalidOperationException("Actor context leaked across transactions; stop.");
        Console.WriteLine("PASS official transaction endpoint, same restricted role, transaction-local context reset and diagnostic transaction lock. No source/configuration/record writes.");
    }
}
