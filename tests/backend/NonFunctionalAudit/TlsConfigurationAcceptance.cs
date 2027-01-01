using System.Diagnostics;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Npgsql;

/// <summary>Read-only TLS acceptance and sequential latency samples. Never changes
/// the host/configuration, grants, provider settings, records or OS trust store.</summary>
internal static class TlsConfigurationAcceptance
{
    private const string TrustedRootFingerprint="807025AD50D4ED219D2C9C7D299C004F824EB00CF7F65AFEF607D07B72E6CAFA";
    public static async Task Run(NpgsqlConnectionStringBuilder stored,string output,string caPath)
    {
        var checks=new List<object>();var failures=new List<string>();
        using var deadline=new CancellationTokenSource(TimeSpan.FromMinutes(4));var ct=deadline.Token;
        try {
            if(stored.Host?.EndsWith(".pooler.supabase.com",StringComparison.OrdinalIgnoreCase)!=true||stored.Port!=5432)
                throw new InvalidOperationException("Established session pooler required.");
            var path=Path.GetFullPath(caPath);
            if(!File.Exists(path)||new FileInfo(path).Length>65536)throw new InvalidOperationException("Bounded CA file required.");
            var pem=await File.ReadAllTextAsync(path,ct);
            if(pem.Contains("PRIVATE KEY",StringComparison.Ordinal))throw new InvalidOperationException("Public CA only.");
            using var root=pem.Contains("BEGIN CERTIFICATE",StringComparison.Ordinal)?X509Certificate2.CreateFromPem(pem):X509CertificateLoader.LoadCertificateFromFile(path);
            var fingerprint=root.GetCertHashString(HashAlgorithmName.SHA256);
            var valid=root.NotBefore.ToUniversalTime()<=DateTime.UtcNow&&root.NotAfter.ToUniversalTime()>DateTime.UtcNow;
            var isCa=root.Extensions.OfType<X509BasicConstraintsExtension>().SingleOrDefault()?.CertificateAuthority==true;
            using var localChain=new X509Chain();localChain.ChainPolicy.TrustMode=X509ChainTrustMode.CustomRootTrust;
            localChain.ChainPolicy.CustomTrustStore.Add(root);localChain.ChainPolicy.RevocationMode=X509RevocationMode.NoCheck;
            var rootChain=localChain.Build(root);
            checks.Add(new{name="downloaded_ca",valid,isCa,rootChain,root.Subject,root.Issuer,
                notBeforeUtc=root.NotBefore.ToUniversalTime(),expiresUtc=root.NotAfter.ToUniversalTime(),sha256=fingerprint,
                matchesPriorTrustedEvidence=fingerprint==TrustedRootFingerprint,hasPrivateKey=root.HasPrivateKey});
            if(!valid||!isCa||!rootChain||fingerprint!=TrustedRootFingerprint||root.HasPrivateKey)
                throw new InvalidOperationException("Downloaded CA validation failed.");
            using(var http=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(20)}) {
                var bytes=await http.GetByteArrayAsync("https://supabase-downloads.s3-ap-southeast-1.amazonaws.com/prod/ssl/prod-ca-2021.crt",ct);
                if(bytes.Length>65536)throw new InvalidOperationException("Official CA exceeded bound.");
                var officialText=System.Text.Encoding.ASCII.GetString(bytes);
                using var official=officialText.Contains("BEGIN CERTIFICATE",StringComparison.Ordinal)?X509Certificate2.CreateFromPem(officialText):X509CertificateLoader.LoadCertificate(bytes);
                var matches=official.GetCertHashString(HashAlgorithmName.SHA256)==fingerprint;
                checks.Add(new{name="official_https_ca_comparison",matches});
                if(!matches)throw new InvalidOperationException("Official CA mismatch.");
            }
            // This ephemeral unrelated CA is public fixture material. Its private
            // key remains in memory and is disposed, never exported or installed.
            using var key=RSA.Create(2048);
            var request=new CertificateRequest("CN=CONFLUMIX unrelated negative-test CA",key,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
            request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true,false,0,true));
            request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign,true));
            using var unrelated=request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1),DateTimeOffset.UtcNow.AddDays(1));
            async Task StreamProbe(string name,X509Certificate2 trust,string target,bool expectedSuccess,SslPolicyErrors requiredError=SslPolicyErrors.None) {
                SslPolicyErrors? errors=null;string? protocol=null;object? peer=null;bool success=false;string? category=null;
                try {
                    using var tcp=new TcpClient();await tcp.ConnectAsync(stored.Host!,stored.Port,ct);
                    var wire=tcp.GetStream();await wire.WriteAsync(new byte[]{0,0,0,8,4,210,22,47},ct);
                    var reply=new byte[1];await wire.ReadExactlyAsync(reply,ct);if(reply[0]!=(byte)'S')throw new InvalidOperationException("TLS not offered.");
                    using var tls=new SslStream(wire,false,(_,cert,chain,policyErrors)=>{
                        errors=policyErrors;
                        peer=new{subject=cert?.Subject,issuer=cert?.Issuer,chainStatuses=chain?.ChainStatus.Select(x=>x.Status.ToString()).ToArray()};
                        return policyErrors==SslPolicyErrors.None; // Observe, never bypass errors.
                    });
                    var policy=new X509ChainPolicy{TrustMode=X509ChainTrustMode.CustomRootTrust,RevocationMode=X509RevocationMode.NoCheck};
                    policy.CustomTrustStore.Add(trust);
                    await tls.AuthenticateAsClientAsync(new SslClientAuthenticationOptions{TargetHost=target,CertificateChainPolicy=policy},ct);
                    success=true;protocol=tls.SslProtocol.ToString();
                }catch(Exception error){category=error.GetType().Name;}
                var passed=success==expectedSuccess&&(expectedSuccess?errors==SslPolicyErrors.None:errors.HasValue&&(errors.Value&requiredError)==requiredError);
                checks.Add(new{name,passed,connected=success,policyErrors=errors?.ToString(),protocol,category,peer,
                    credentialsSent=false,networkEndpointChanged=false});
                if(!passed)failures.Add(name);
            }
            await StreamProbe("chain_and_hostname_positive",root,stored.Host!,true);
            await StreamProbe("untrusted_ca_rejected",unrelated,stored.Host!,false,SslPolicyErrors.RemoteCertificateChainErrors);
            await StreamProbe("mismatched_hostname_rejected",root,"conflumix-name-mismatch.invalid",false,SslPolicyErrors.RemoteCertificateNameMismatch);

            var candidate=new NpgsqlConnectionStringBuilder(stored.ConnectionString){SslMode=SslMode.VerifyFull,RootCertificate=path,Pooling=false};
            await using(var source=new NpgsqlDataSourceBuilder(candidate.ConnectionString).Build()) {
                await using var connection=await source.OpenConnectionAsync(ct);
                await Restricted(connection,ct);checks.Add(new{name="npgsql_verify_full_positive",passed=true,restrictedIdentity=true});
            }
            var unrelatedPath=Path.Combine(Path.GetDirectoryName(output)!,"unrelated-ca-fixture-"+Guid.NewGuid().ToString("N")+".crt");
            try {
                await File.WriteAllTextAsync(unrelatedPath,unrelated.ExportCertificatePem(),ct);
                async Task NpgsqlNegative(string name,string ca,bool mismatch) {
                    var options=new NpgsqlConnectionStringBuilder(candidate.ConnectionString){RootCertificate=ca};
                    var builder=new NpgsqlDataSourceBuilder(options.ConnectionString);
                    if(mismatch)builder.UseSslClientAuthenticationOptionsCallback(x=>x.TargetHost="conflumix-name-mismatch.invalid");
                    bool connected=false;var categories=new List<string>();bool tlsFailure=false;
                    try {await using var source=builder.Build();await using var c=await source.OpenConnectionAsync(ct);connected=true;}
                    catch(Exception error){for(Exception? e=error;e is not null;e=e.InnerException){categories.Add(e.GetType().Name);tlsFailure|=e is System.Security.Authentication.AuthenticationException;}}
                    var passed=!connected&&tlsFailure;
                    checks.Add(new{name,passed,connected,errorCategories=categories,networkEndpointChanged=false,validationCallbackOverridden=false});
                    if(!passed)failures.Add(name);
                }
                await NpgsqlNegative("npgsql_untrusted_ca_rejected",unrelatedPath,false);
                await NpgsqlNegative("npgsql_mismatched_hostname_rejected",path,true);
            }finally{if(File.Exists(unrelatedPath))File.Delete(unrelatedPath);}
            if(failures.Count!=0)throw new InvalidOperationException("TLS rejection preflight failed.");

            checks.Add(new{name="stored_configuration",sslMode=stored.SslMode.ToString(),hasRootCertificate=!string.IsNullOrWhiteSpace(stored.RootCertificate),
                rootMatchesApprovedPath=string.Equals(stored.RootCertificate,path,StringComparison.OrdinalIgnoreCase),stored.Port,
                stored.Pooling,stored.MaxPoolSize,stored.MinPoolSize,stored.Timeout,stored.CommandTimeout,stored.ConnectionIdleLifetime,
                stored.ConnectionPruningInterval,stored.MaxAutoPrepare,stored.NoResetOnClose,stored.Multiplexing});
            // Sequential sampling: at most one extra DB connection, no load test.
            // Stored credentials/host/timeouts unchanged; diagnostic pool max1.
            var physical=new List<double>();
            var unpooled=new NpgsqlConnectionStringBuilder(stored.ConnectionString){Pooling=false,ApplicationName="CONFLUMIX.TlsAcceptance"};
            for(var i=0;i<5;i++) {
                await using var c=new NpgsqlConnection(unpooled.ConnectionString);var timer=Stopwatch.StartNew();
                await c.OpenAsync(ct);physical.Add(timer.Elapsed.TotalMilliseconds);
            }
            checks.Add(new{name="physical_connection_acquisition",n=physical.Count,samplesMs=physical});
            var pooled=new NpgsqlConnectionStringBuilder(stored.ConnectionString){Pooling=true,MaxPoolSize=1,MinPoolSize=0,
                ConnectionIdleLifetime=30,ConnectionPruningInterval=5,MaxAutoPrepare=0,NoResetOnClose=false,ApplicationName="CONFLUMIX.TlsAcceptance"};
            await using(var source=new NpgsqlDataSourceBuilder(pooled.ConnectionString).Build()) {
                await using(var warm=await source.OpenConnectionAsync(ct))await Restricted(warm,ct);
                var acquire=new List<double>();var ping=new List<double>();
                for(var i=0;i<20;i++) {
                    var timer=Stopwatch.StartNew();await using var c=await source.OpenConnectionAsync(ct);acquire.Add(timer.Elapsed.TotalMilliseconds);
                    await using var q=new NpgsqlCommand("SELECT 1",c);timer.Restart();await q.ExecuteScalarAsync(ct);ping.Add(timer.Elapsed.TotalMilliseconds);
                }
                checks.Add(new{name="pooled_connection_acquisition",n=acquire.Count,samplesMs=acquire});
                checks.Add(new{name="warm_query_select1",n=ping.Count,samplesMs=ping});
                await using var connection=await source.OpenConnectionAsync(ct);
                await using var tx=await connection.BeginTransactionAsync(ct);
                try {
                    await using(var bounds=new NpgsqlCommand("SET TRANSACTION READ ONLY; SET LOCAL statement_timeout='3s'; SET LOCAL lock_timeout='500ms'",connection,tx))await bounds.ExecuteNonQueryAsync(ct);
                    foreach(var(mode,table)in new[]{("TROVE","product_listing"),("RELAY","reuse_listing"),("FORGE","task"),("HAVEN","donation_resource")}) {
                        var sql=$"SELECT count(*) FROM (SELECT id FROM app.{table} ORDER BY id LIMIT 12) AS bounded";
                        var samples=new List<double>();
                        for(var i=0;i<5;i++){await using var q=new NpgsqlCommand(sql,connection,tx);var timer=Stopwatch.StartNew();await q.ExecuteScalarAsync(ct);samples.Add(timer.Elapsed.TotalMilliseconds);}
                        await using var plan=new NpgsqlCommand("EXPLAIN (ANALYZE,FORMAT JSON) "+sql,connection,tx);
                        using var parsed=JsonDocument.Parse((string)(await plan.ExecuteScalarAsync(ct))!);var item=parsed.RootElement[0];
                        checks.Add(new{name="bounded_mode_read",mode,n=samples.Count,samplesMs=samples,
                            serverPlanN=1,serverExecutionMs=item.GetProperty("Execution Time").GetDouble(),serverPlanningMs=item.GetProperty("Planning Time").GetDouble(),
                            scope="Structural bounded read only; actual domain authorization/analytics tested separately over authenticated HTTP."});
                    }
                    await using(var q=new NpgsqlCommand("SELECT ssl,version,cipher FROM pg_stat_ssl WHERE pid=pg_backend_pid()",connection,tx)) {
                        await using var reader=await q.ExecuteReaderAsync(ct);await reader.ReadAsync(ct);
                        checks.Add(new{name="pooler_to_postgres_tls",encrypted=reader.GetBoolean(0),protocol=reader.IsDBNull(1)?null:reader.GetString(1),cipher=reader.IsDBNull(2)?null:reader.GetString(2),
                            scope="Current Postgres backend segment; not the separately verified client-to-pooler segment."});
                    }
                    foreach(var setting in new[]{"ssl","ssl_min_protocol_version"}) {
                        await using(var save=new NpgsqlCommand("SAVEPOINT optional_tls_metadata",connection,tx))await save.ExecuteNonQueryAsync(ct);
                        try {
                            await using var q=new NpgsqlCommand("SELECT current_setting(@setting,true)",connection,tx);q.Parameters.AddWithValue("setting",setting);
                            checks.Add(new{name="postgres_tls_capability",setting,value=await q.ExecuteScalarAsync(ct),note="Capability is not enforcement."});
                        }catch(PostgresException error)when(error.SqlState=="42501") {
                            await using(var restore=new NpgsqlCommand("ROLLBACK TO SAVEPOINT optional_tls_metadata",connection,tx))await restore.ExecuteNonQueryAsync(ct);
                            checks.Add(new{name="postgres_tls_capability",setting,status="Restricted runtime role cannot inspect optional server parameter",sqlState=error.SqlState});
                        }
                        await using(var release=new NpgsqlCommand("RELEASE SAVEPOINT optional_tls_metadata",connection,tx))await release.ExecuteNonQueryAsync(ct);
                    }
                    await using(var q=new NpgsqlCommand("""
                        SELECT CASE WHEN a.pid=pg_backend_pid() THEN 'current diagnostic'
                          WHEN a.application_name LIKE 'CONFLUMIX%' THEN 'CONFLUMIX'
                          WHEN a.usename=current_user THEN 'same runtime role / other'
                          ELSE 'other or provider role' END client_class,s.ssl,count(*) sessions
                        FROM pg_stat_activity a LEFT JOIN pg_stat_ssl s ON s.pid=a.pid
                        WHERE a.datname=current_database() AND a.backend_type='client backend'
                        GROUP BY 1,2 ORDER BY 1,2
                        """,connection,tx)) {
                        var rows=new List<object>();await using var reader=await q.ExecuteReaderAsync(ct);
                        while(await reader.ReadAsync(ct))rows.Add(new{clientClass=reader.GetString(0),encrypted=reader.IsDBNull(1)?(bool?)null:reader.GetBoolean(1),count=reader.GetInt64(2)});
                        checks.Add(new{name="visible_database_client_segments",rows,note="Point-in-time visibility only; no client addresses, usernames, query text or credentials exported. Offline/team/deployed clients not certified."});
                    }
                }finally{await tx.RollbackAsync(CancellationToken.None);}
            }
        }catch(Exception error){failures.Add(error is PostgresException pg?"PostgresException:"+pg.SqlState:error.GetType().Name);}
        await File.WriteAllTextAsync(output,JsonSerializer.Serialize(new{utc=DateTimeOffset.UtcNow,passed=failures.Count==0,
            scope="Read-only TLS/configuration/latency diagnostics. No app/provider settings changed; only one extra native DB connection at once. Default Npgsql revocation checking unchanged.",checks,failures},new JsonSerializerOptions{WriteIndented=true}),CancellationToken.None);
        Console.WriteLine(JsonSerializer.Serialize(new{tlsConfigurationAcceptance=failures.Count==0,checks=checks.Count,failures}));
        if(failures.Count!=0)Environment.ExitCode=1;
    }
    private static async Task Restricted(NpgsqlConnection c,CancellationToken ct) {
        await using var q=new NpgsqlCommand("SELECT NOT rolsuper AND NOT rolbypassrls AND NOT rolcreatedb AND NOT rolcreaterole AND pg_has_role(current_user,'conflumix_app','MEMBER') FROM pg_roles WHERE rolname=current_user",c);
        if(await q.ExecuteScalarAsync(ct) is not true)throw new InvalidOperationException("Restricted runtime login required.");
    }
}
