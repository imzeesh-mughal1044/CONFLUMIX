using System.Net;
using Npgsql;

// Shared by mutation acceptance runners. Never reads application User Secrets.
internal static class PostgresIsolation
{
    internal const string Variable = "CONFLUMIX_ISOLATED_POSTGRES";
    internal const string Database = "conflumix_11a_synthetic";
    internal const string Marker = "CONFLUMIX Configuration11A synthetic-only disposable database";

    internal static NpgsqlConnectionStringBuilder Options(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new InvalidOperationException("Isolated PostgreSQL configuration is required; no hosted fallback.");
        var b = new NpgsqlConnectionStringBuilder(value);
        // Literal address prevents DNS aliases, multi-host endpoints and accidental pooler use.
        if (b.Host != "127.0.0.1" || b.Port != 55432 || b.Database != Database || b.Username != "conflumix_api_login")
            throw new InvalidOperationException("Only the approved loopback synthetic test endpoint is permitted.");
        b.Pooling = false; b.Multiplexing = false; b.MaxAutoPrepare = 0;
        b.MaxPoolSize = 4; b.MinPoolSize = 0; b.Timeout = 5; b.CommandTimeout = 20;
        b.ApplicationName = "CONFLUMIX.Configuration11A.Isolated";
        return b;
    }

    internal static async Task<NpgsqlConnection> Open(CancellationToken ct = default)
    {
        var b = Options(Environment.GetEnvironmentVariable(Variable));
        var c = new NpgsqlConnection(b.ConnectionString);
        try
        {
            await c.OpenAsync(ct);
            if (c.PostgreSqlVersion.Major != 17)
                throw new InvalidOperationException("PostgreSQL major version must match the verified hosted version 17.");
            await using var q = new NpgsqlCommand("""
                SELECT current_database(),current_user::text,inet_server_addr()::text,
                  shobj_description(d.oid,'pg_database'),
                  NOT r.rolsuper AND NOT r.rolbypassrls AND NOT r.rolcreatedb AND NOT r.rolcreaterole,
                  pg_has_role(current_user,'conflumix_app','MEMBER'),
                  to_regclass('app.haven_listing_opportunity') IS NOT NULL,
                  to_regclass('app.acquisition_transition') IS NOT NULL
                FROM pg_database d JOIN pg_roles r ON r.rolname=current_user
                WHERE d.datname=current_database()
                """, c);
            await using var reader = await q.ExecuteReaderAsync(ct);
            if (!await reader.ReadAsync(ct) || reader.GetString(0) != Database || reader.GetString(1) != "conflumix_api_login"
                || reader.IsDBNull(2) || !IPAddress.TryParse(reader.GetString(2), out var address) || !IPAddress.IsLoopback(address)
                || reader.IsDBNull(3) || reader.GetString(3) != Marker || !reader.GetBoolean(4) || !reader.GetBoolean(5)
                || !reader.GetBoolean(6) || !reader.GetBoolean(7))
                throw new InvalidOperationException("Isolated server identity, restricted role, schema or synthetic marker verification failed.");
            return c;
        }
        catch { await c.DisposeAsync(); throw; }
    }

    internal static int SelfTest()
    {
        const string allowed = "Host=127.0.0.1;Port=55432;Database=conflumix_11a_synthetic;Username=conflumix_api_login";
        var cases = new string?[] { null, "", allowed.Replace("127.0.0.1", "localhost"), allowed.Replace("127.0.0.1", "db.example.com"),
            allowed.Replace("127.0.0.1", "127.0.0.1,db.example.com"), allowed.Replace("55432", "5432"),
            allowed.Replace(Database, "postgres"), allowed.Replace("conflumix_api_login", "postgres") };
        foreach (var value in cases)
        {
            try { Options(value); throw new Exception("Unsafe endpoint admitted."); }
            catch (InvalidOperationException) { }
        }
        var safe = Options(allowed + ";Pooling=true;Maximum Pool Size=100;Multiplexing=true");
        if (safe.Pooling || safe.Multiplexing || safe.MaxPoolSize != 4) throw new Exception("Isolation connection bounds lost.");
        return cases.Length + 1;
    }
}
