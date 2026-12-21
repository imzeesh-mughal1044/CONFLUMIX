using Npgsql;
using System.Text.Json;

internal static class TransactionReuseProbe
{
    internal static async Task Run(bool skipClientReset)
    {
        var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Microsoft","UserSecrets","358379f0-303c-4c1f-93b2-43f9d9d8cb9e","secrets.json");
        using var settings=JsonDocument.Parse(await File.ReadAllTextAsync(path));
        var options=new NpgsqlConnectionStringBuilder(settings.RootElement.GetProperty("ConnectionStrings:Conflumix").GetString());
        if(options.Host?.EndsWith(".pooler.supabase.com",StringComparison.OrdinalIgnoreCase)!=true)throw new Exception("Unexpected endpoint");
        options.Port=6543;options.Pooling=true;options.MaxPoolSize=1;options.MinPoolSize=0;options.MaxAutoPrepare=0;options.Multiplexing=false;options.NoResetOnClose=skipClientReset;options.Timeout=5;options.CommandTimeout=3;
        await using var source=new NpgsqlDataSourceBuilder(options.ConnectionString).Build();
        for(var i=0;i<8;i++){
            await using var c=await source.OpenConnectionAsync();
            await using var tx=await c.BeginTransactionAsync();
            await using(var check=new NpgsqlCommand("SELECT current_user,coalesce(current_setting('app.lifecycle_actor',true),'')",c,tx))
            await using(var r=await check.ExecuteReaderAsync()){await r.ReadAsync();if(r.GetString(0)!="conflumix_api_login"||r.GetString(1)!="")throw new Exception("Restricted identity/context reset failed");}
            var actor=Guid.NewGuid().ToString();
            await using(var check=new NpgsqlCommand("SELECT set_config('app.lifecycle_actor',@actor,true)",c,tx)){check.Parameters.AddWithValue("actor",actor);if((string)(await check.ExecuteScalarAsync())! !=actor)throw new Exception("Transaction actor mismatch");}
            await tx.CommitAsync();
            Console.WriteLine($"PASS pooled transaction reuse {i+1}, clientReset={!skipClientReset}; actor isolated");
        }
        Console.WriteLine("PASS pooled reuse and alternating transaction identity; no database records written.");
    }
}
