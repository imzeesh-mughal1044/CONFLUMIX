using Npgsql;

namespace Conflumix.Api;

public static class DatabaseConnectionPolicy
{
    // The hosted session pool is shared with other authorized tools/services.
    // Bound this process locally; never increase hosted limits or runtime privileges.
    public static NpgsqlConnectionStringBuilder Options(string connectionString,int budget=4,bool transactionPool=false)
    {
        var options=new NpgsqlConnectionStringBuilder(connectionString);
        if(transactionPool)
        {
            if(options.Host?.EndsWith(".pooler.supabase.com",StringComparison.OrdinalIgnoreCase)!=true||options.Port is not (5432 or 6543))
                throw new ArgumentException("Transaction pooling requires the existing Supabase pooler endpoint.");
            options.Port=6543;
            options.MaxAutoPrepare=0;
            // Supavisor transaction mode cannot consume Npgsql's pipelined session
            // reset batch. Actor settings are SET LOCAL inside every transaction;
            // transaction completion clears them (verified with pooled reuse/RLS tests).
            options.NoResetOnClose=true;
            options.Multiplexing=false;
        }
        options.MaxPoolSize=Math.Min(options.MaxPoolSize,Math.Clamp(budget,1,100));
        options.MinPoolSize=Math.Min(options.MinPoolSize,options.MaxPoolSize);
        options.ConnectionIdleLifetime=Math.Min(options.ConnectionIdleLifetime,30);
        if(string.IsNullOrWhiteSpace(options.ApplicationName))options.ApplicationName="CONFLUMIX.API";
        return options;
    }
    public static bool CapacityFailure(Exception? error)=>error is PostgresException pg &&
        (pg.SqlState=="53300"||pg.SqlState=="XX000"&&pg.MessageText.Contains("EMAXCONNSESSION",StringComparison.Ordinal));
    // Npgsql can wrap a connection-handshake deadline in OperationCanceledException
    // without marking it transient. Do not classify PostgreSQL permission/query errors
    // or certificate-validation failures as retryable transport failures.
    public static bool TransportFailure(Exception? error)=>error is NpgsqlException pg &&
        (pg.IsTransient||pg is not PostgresException&&pg.InnerException is OperationCanceledException);
}
