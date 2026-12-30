using System.Diagnostics;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Npgsql;

internal static class ContinuationPreflight
{
    public static async Task Run(NpgsqlConnectionStringBuilder established,string output,string? caPath)
    {
        var evidence=new List<object>();
        using var deadline=new CancellationTokenSource(TimeSpan.FromMinutes(3));
        var ct=deadline.Token;
        // PostgreSQL SSLRequest, followed by ordinary OS certificate/name checks.
        // No credentials are sent on this diagnostic socket and errors never pass.
        object? certificate=null;
        try {
            using var tcp=new TcpClient();await tcp.ConnectAsync(established.Host!,established.Port,ct);
            var wire=tcp.GetStream();await wire.WriteAsync(new byte[]{0,0,0,8,4,210,22,47},ct);
            var reply=new byte[1];await wire.ReadExactlyAsync(reply,ct);
            if(reply[0]!=(byte)'S')throw new AuthenticationException();
            using var tls=new SslStream(wire,false,(_,cert,chain,errors)=>{
                certificate=new { errors=errors.ToString(),chainStatus=chain?.ChainStatus.Select(x=>x.Status.ToString()).ToArray(),
                    chain=chain?.ChainElements.Cast<X509ChainElement>().Select(x=>new{
                        x.Certificate.Subject,x.Certificate.Issuer,expiresUtc=x.Certificate.NotAfter.ToUniversalTime(),
                        sha256=x.Certificate.GetCertHashString(System.Security.Cryptography.HashAlgorithmName.SHA256)
                    }).ToArray() };
                return errors==SslPolicyErrors.None;
            });
            await tls.AuthenticateAsClientAsync(new SslClientAuthenticationOptions{TargetHost=established.Host!},ct);
            evidence.Add(new{name="os_certificate_validation",verified=true,protocol=tls.SslProtocol.ToString(),certificate});
        } catch(Exception error) when(error is not OutOfMemoryException) {
            evidence.Add(new{name="os_certificate_validation",verified=false,category=error.GetType().Name,certificate});
        }
        var strict=new NpgsqlConnectionStringBuilder(established.ConnectionString){SslMode=SslMode.VerifyFull,Pooling=false};
        if(caPath is not null) {
            var path=Path.GetFullPath(caPath);
            if(!File.Exists(path)||new FileInfo(path).Length>1024*1024)throw new ArgumentException("Bounded dashboard CA file required.");
            strict.RootCertificate=path;
        }
        try {
            await using var verified=new NpgsqlConnection(strict.ConnectionString);var watch=Stopwatch.StartNew();
            await verified.OpenAsync(ct);
            await using var identity=new NpgsqlCommand("SELECT NOT rolsuper AND NOT rolbypassrls AND NOT rolcreatedb AND NOT rolcreaterole AND pg_has_role(current_user,'conflumix_app','MEMBER') FROM pg_roles WHERE rolname=current_user",verified);
            if(await identity.ExecuteScalarAsync(ct) is not true)throw new InvalidOperationException("Restricted identity required.");
            evidence.Add(new{name="restricted_verify_full",verified=true,elapsedMs=watch.Elapsed.TotalMilliseconds,explicitDashboardCa=caPath is not null});
        } catch(Exception error) when(error is not OutOfMemoryException) {
            evidence.Add(new{name="restricted_verify_full",verified=false,category=error.GetType().Name,innerCategory=error.InnerException?.GetType().Name,explicitDashboardCa=caPath is not null});
        }
        await using var source=new NpgsqlDataSourceBuilder(established.ConnectionString).Build();
        await using var connection=await source.OpenConnectionAsync(ct);
        async Task Probe(string name,string sql,Action<NpgsqlCommand>? bind=null) {
            await using var tx=await connection.BeginTransactionAsync(ct);
            try {
                await using(var bounds=new NpgsqlCommand("SET TRANSACTION READ ONLY; SET LOCAL statement_timeout='3s'; SET LOCAL lock_timeout='500ms'",connection,tx))await bounds.ExecuteNonQueryAsync(ct);
                await using var command=new NpgsqlCommand(sql,connection,tx);var rows=new List<Dictionary<string,object?>>();var watch=Stopwatch.StartNew();
                bind?.Invoke(command);
                await using(var reader=await command.ExecuteReaderAsync(ct))while(await reader.ReadAsync(ct)) {
                    if(rows.Count>=200)throw new InvalidOperationException("Metadata bound exceeded.");
                    var row=new Dictionary<string,object?>();for(var i=0;i<reader.FieldCount;i++)row[reader.GetName(i)]=reader.IsDBNull(i)?null:reader.GetValue(i);rows.Add(row);
                }
                evidence.Add(new{name,status="read-only verified",elapsedMs=watch.Elapsed.TotalMilliseconds,rows});
            }catch(PostgresException error){evidence.Add(new{name,status="restricted role cannot verify",sqlState=error.SqlState});}
            finally{await tx.RollbackAsync(ct);}
        }
        await Probe("promotion_index_complete_definition","""
            SELECT c.relname,pg_get_indexdef(i.indexrelid) definition,pg_get_expr(i.indpred,i.indrelid) predicate,
              pg_get_expr(i.indexprs,i.indrelid) expressions,i.indisvalid,i.indisready,i.indislive,i.indisunique,
              i.indisprimary,i.indisreplident,i.indkey::text keys,i.indclass::text opclasses,
              i.indcollation::text collations,i.indoption::text options,i.indnkeyatts,i.indnatts,
              am.amname,c.reloptions,pg_relation_size(c.oid) bytes,s.idx_scan,
              EXISTS(SELECT 1 FROM pg_constraint WHERE conindid=c.oid) constraint_dependency,
              EXISTS(SELECT 1 FROM pg_inherits WHERE inhrelid=c.oid OR inhparent=c.oid) partition_dependency
            FROM pg_index i JOIN pg_class c ON c.oid=i.indexrelid JOIN pg_am am ON am.oid=c.relam
            LEFT JOIN pg_stat_user_indexes s ON s.indexrelid=c.oid
            WHERE i.indexrelid IN (to_regclass('app.idx_promotion_store_enabled'),to_regclass('app.ix_promotion_store_schedule')) ORDER BY c.relname
            """);
        await Probe("promotion_incoming_dependencies","""
            SELECT c.relname,d.deptype,pg_describe_object(d.classid,d.objid,d.objsubid) dependent
            FROM pg_depend d JOIN pg_class c ON d.refobjid=c.oid AND d.refclassid='pg_class'::regclass
            WHERE c.oid IN(to_regclass('app.idx_promotion_store_enabled'),to_regclass('app.ix_promotion_store_schedule')) ORDER BY 1,2,3
            """);
        await Probe("session_guard_prerequisite_metadata","""
            SELECT c.relname,c.relrowsecurity,c.relforcerowsecurity,a.attname,format_type(a.atttypid,a.atttypmod) type
            FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace JOIN pg_attribute a ON a.attrelid=c.oid
            WHERE n.nspname='auth' AND c.relname='sessions' AND a.attnum>0 AND NOT a.attisdropped
            AND a.attname IN ('id','user_id','not_after','created_at','refreshed_at') ORDER BY a.attnum
            """);
        await Probe("session_guard_existing_policy_metadata","""
            SELECT p.polname,p.polcmd,p.polpermissive,p.polroles::text roles
            FROM pg_policy p WHERE p.polrelid=to_regclass('auth.sessions') ORDER BY p.polname
            """);
        await Probe("session_guard_policy_view_metadata","SELECT policyname,permissive,roles::text,cmd FROM pg_policies WHERE schemaname='auth' AND tablename='sessions' ORDER BY policyname");
        await using(var tx=await connection.BeginTransactionAsync(ct)) {
            try {
                await using(var bounds=new NpgsqlCommand("SET TRANSACTION READ ONLY; SET LOCAL statement_timeout='3s'",connection,tx))await bounds.ExecuteNonQueryAsync(ct);
                var samples=new List<double>();
                for(var i=0;i<10;i++) {var watch=Stopwatch.StartNew();await using var ping=new NpgsqlCommand("SELECT 1",connection,tx);await ping.ExecuteScalarAsync(ct);samples.Add(watch.Elapsed.TotalMilliseconds);}
                evidence.Add(new{name="session_guard_warm_roundtrip_floor",samplesMs=samples,note="Ten sequential SELECT 1 statements on one established connection; network/client floor, NOT an installed Auth guard benchmark or capacity test."});
            }finally{await tx.RollbackAsync(ct);}
        }
        await Probe("promotion_predicate_plan","EXPLAIN (FORMAT JSON) SELECT id FROM app.promotion WHERE store_id='00000000-0000-0000-0000-000000000000'::uuid AND enabled AND start_date<=CURRENT_DATE AND end_date>=CURRENT_DATE");
        var initializedSql=(string)typeof(Conflumix.Api.ProfileStore).GetProperty("InitializedAccountSql",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic)!.GetValue(null)!;
        await Probe("initialized_profile_plan_only_no_execution","EXPLAIN (FORMAT JSON) "+initializedSql,command=>{
            command.Parameters.AddWithValue("auth_user_id",Guid.Empty);
            command.Parameters.AddWithValue("email","readonly-plan@fixture.invalid");
        });
        await Probe("retention_readonly_metadata","""
            SELECT table_name,column_name,data_type FROM information_schema.columns WHERE table_schema='app'
            AND (table_name LIKE '%engagement%' OR table_name LIKE '%audit%' OR table_name LIKE '%snapshot%' OR table_name IN ('notification','uploaded_asset'))
            AND (column_name LIKE '%at' OR column_name LIKE '%time%' OR column_name LIKE '%date%') ORDER BY 1,2
            """);
        // Count only. Histories are protected, regardless of age; no deletion list.
        foreach(var (table,column) in new[]{("marketplace_engagement_event","occurred_at"),("reuse_engagement_event","occurred_at"),("notification","created_at"),("uploaded_asset","created_at")})
            await Probe("protected_retention_count_"+table,$"SELECT count(*) total,count(*) FILTER (WHERE {column}<CURRENT_TIMESTAMP-INTERVAL '90 days') older_than_90d,count(*) FILTER (WHERE {column}>=date_trunc('month',CURRENT_TIMESTAMP)) current_month,min({column}) first_observed,max({column}) last_observed FROM app.{table}");
        await File.WriteAllTextAsync(output,JsonSerializer.Serialize(new{utc=DateTimeOffset.UtcNow,safety="Established restricted login/session pooler; maximum one sequential diagnostic connection; no app config or provider change, transactions read-only and rolled back; counts/certificate/index metadata only.",evidence},new JsonSerializerOptions{WriteIndented=true}),ct);
        Console.WriteLine("Read-only continuation preflight complete; sanitized evidence saved.");
    }
    private sealed class AuthenticationException:Exception { }
}
