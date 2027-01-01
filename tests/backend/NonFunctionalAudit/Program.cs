using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Npgsql;
using NpgsqlTypes;

// Uses only the established restricted API login. Never prints connection strings,
// credentials, private records or full exception objects. Metadata probes are read-only;
// the explicit CRUD mode uses isolated unpublished fixtures and always rolls back.
if (args.Length is <1 or >3 || (args.Length>=2 && args[1] is not ("--rollback-crud" or "--catalog-followup" or "--continuation-preflight" or "--profile-projection" or "--tls-configuration" or "--index-preflight")) || (args.Length==3 && args[1] is not ("--continuation-preflight" or "--tls-configuration"))) throw new ArgumentException("Specify an approved external JSON output path and optional audit mode.");
var output = Path.GetFullPath(args[0]);
var repo = Directory.GetCurrentDirectory();
if (output.StartsWith(repo + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
    throw new ArgumentException("Keep hosted audit metadata outside the repository.");
var config = new ConfigurationBuilder().AddUserSecrets("358379f0-303c-4c1f-93b2-43f9d9d8cb9e").Build();
var options = new NpgsqlConnectionStringBuilder(config.GetConnectionString("Conflumix")) {
    MaxPoolSize = 1, MinPoolSize = 0, Timeout = 15, CommandTimeout = 3,
    MaxAutoPrepare = 0, ApplicationName = "CONFLUMIX.ReadOnlyAcceptance"
};
if (options.Host?.EndsWith(".pooler.supabase.com", StringComparison.OrdinalIgnoreCase) != true || options.Port != 5432 ||
    options.SslMode is SslMode.Disable or SslMode.Allow)
    throw new InvalidOperationException("Preserve the established TLS session-pooler configuration.");
if(args.Length==3 && args[1]=="--tls-configuration") {
    await TlsConfigurationAcceptance.Run(new NpgsqlConnectionStringBuilder(config.GetConnectionString("Conflumix")),output,args[2]);
    return;
}
if(args.Length==2 && args[1]=="--index-preflight") {
    await IndexConfigurationPreflight.Run(options,output);
    return;
}
if(args.Length==2 && args[1]=="--profile-projection") {
    await using var profileSource=new NpgsqlDataSourceBuilder(options.ConnectionString).Build();
    await using var profileConnection=await profileSource.OpenConnectionAsync();
    await ProfileProjection.Run(profileConnection,output);
    return;
}
if(args.Length>=2 && args[1]=="--continuation-preflight") {
    await ContinuationPreflight.Run(options,output,args.Length==3?args[2]:null);
    return;
}
await using var source = new NpgsqlDataSourceBuilder(options.ConnectionString).Build();
var acquisition = new List<double>();
object strictTls;
try {
    var verifiedOptions = new NpgsqlConnectionStringBuilder(options.ConnectionString) { SslMode = SslMode.VerifyFull, Pooling = false };
    await using var verified = new NpgsqlConnection(verifiedOptions.ConnectionString);
    await verified.OpenAsync();
    strictTls = new { verified = true, mode = "VerifyFull", note = "Separate read-only handshake using normal certificate and hostname validation; no provider settings changed." };
} catch (Exception error) {
    strictTls = new { verified = false, category = error.GetType().Name, note = "Certificate/hostname verified connection unavailable; no insecure fallback introduced." };
}
NpgsqlConnection? current = null;
for (var i = 0; i < 3; i++) {
    var watch = Stopwatch.StartNew();
    current = await source.OpenConnectionAsync();
    acquisition.Add(watch.Elapsed.TotalMilliseconds);
    if (i < 2) await current.DisposeAsync();
}
await using var connection = current!;
await using (var identity = new NpgsqlCommand("SELECT NOT rolsuper AND NOT rolbypassrls AND NOT rolcreatedb AND NOT rolcreaterole AND pg_has_role(current_user,'conflumix_app','MEMBER') FROM pg_roles WHERE rolname=current_user", connection))
    if (await identity.ExecuteScalarAsync() is not true) throw new InvalidOperationException("Restricted established runtime role required.");
if (args.Length==2) {
    if(args[1]=="--rollback-crud")await RollbackCrud.Run(connection,output);
    else await CatalogFollowup.Run(connection,output);
    return;
}
var probes = new List<object>();
// Provider HTTPS metadata uses the established server-only Storage key. Only
// bucket flags and public Auth settings are retained, never object listings.
var providerMetadata = new List<object>();
var providerUrl = config["Supabase:Url"];
if (Uri.TryCreate(providerUrl, UriKind.Absolute, out var project) && project.Scheme == "https") {
    using var transport = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(15) };
    foreach (var (name, path, key) in new[] {
        ("storage_bucket_metadata", "/storage/v1/bucket", config["Supabase:SecretKey"]),
        ("public_auth_settings", "/auth/v1/settings", config["Supabase:PublishableKey"])
    }) {
        if (string.IsNullOrWhiteSpace(key)) { providerMetadata.Add(new { name, status = "configured key unavailable" }); continue; }
        try {
            using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(project, path));
            request.Headers.Add("apikey", key);
            if (name.StartsWith("storage")) request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", key);
            using var response = await transport.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
            if (!response.IsSuccessStatusCode) { providerMetadata.Add(new { name, status = (int)response.StatusCode }); continue; }
            await using var stream = await response.Content.ReadAsStreamAsync();
            using var json = await JsonDocument.ParseAsync(stream, new JsonDocumentOptions { MaxDepth = 16 });
            if (name.StartsWith("storage")) {
                var buckets = json.RootElement.EnumerateArray().Select(bucket => new {
                    id = bucket.GetProperty("id").GetString(), isPublic = bucket.GetProperty("public").GetBoolean(),
                    maximumBytes = bucket.TryGetProperty("file_size_limit", out var max) ? max.Clone() : default(JsonElement?),
                    mimeTypes = bucket.TryGetProperty("allowed_mime_types", out var mime) ? mime.Clone() : default(JsonElement?),
                }).ToArray();
                providerMetadata.Add(new { name, status = 200, buckets });
            } else {
                var allowed = new[] { "disable_signup", "mailer_autoconfirm", "phone_autoconfirm", "external" };
                providerMetadata.Add(new { name, status = 200, settings = json.RootElement.EnumerateObject()
                    .Where(property => allowed.Contains(property.Name)).ToDictionary(property => property.Name, property => property.Value.Clone()),
                    limitation = "Public settings do not expose password minimum, session duration, backup entitlement or MFA policy." });
            }
        } catch (Exception error) { providerMetadata.Add(new { name, status = "unavailable", category = error.GetType().Name }); }
    }
}
async Task Probe(string name, string sql, Action<NpgsqlCommand>? bind = null) {
    var watch = Stopwatch.StartNew();
    await using var tx = await connection.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
    try {
        await using (var safety = new NpgsqlCommand("SET TRANSACTION READ ONLY; SET LOCAL statement_timeout='3s'; SET LOCAL lock_timeout='500ms'", connection, tx)) await safety.ExecuteNonQueryAsync();
        await using var command = new NpgsqlCommand(sql, connection, tx);
        bind?.Invoke(command);
        var values = new List<Dictionary<string, object?>>();
        await using (var reader = await command.ExecuteReaderAsync()) {
            while (await reader.ReadAsync()) {
                if (values.Count == 5000) throw new InvalidOperationException("Diagnostic row bound exceeded.");
                var row = new Dictionary<string, object?>();
                for (var i = 0; i < reader.FieldCount; i++) row[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                values.Add(row);
            }
        }
        probes.Add(new { name, status = "verified read-only", elapsedMs = watch.Elapsed.TotalMilliseconds, rows = values });
        Console.WriteLine($"{name}: {values.Count} metadata rows");
    } catch (PostgresException error) {
        probes.Add(new { name, status = "unavailable to restricted role", sqlState = error.SqlState, elapsedMs = watch.Elapsed.TotalMilliseconds });
        Console.WriteLine($"{name}: unavailable ({error.SqlState})");
    } finally { await tx.RollbackAsync(); }
}
await Probe("identity_tls", "SELECT current_user, ssl, version FROM pg_stat_ssl WHERE pid=pg_backend_pid()");
await Probe("roles", "SELECT rolname,rolsuper,rolcreatedb,rolcreaterole,rolreplication,rolbypassrls,rolcanlogin FROM pg_roles WHERE rolname LIKE 'conflumix%' OR rolname IN ('anon','authenticated','service_role') ORDER BY rolname");
await Probe("memberships", "SELECT parent.rolname AS granted_role, member.rolname AS member_role, m.admin_option FROM pg_auth_members m JOIN pg_roles parent ON parent.oid=m.roleid JOIN pg_roles member ON member.oid=m.member WHERE parent.rolname LIKE 'conflumix%' OR member.rolname LIKE 'conflumix%' ORDER BY parent.rolname,member.rolname");
await Probe("tables_rls_grants", "SELECT n.nspname AS schema,c.relname AS name,c.relrowsecurity,c.relforcerowsecurity,has_table_privilege(current_user,c.oid,'SELECT') AS runtime_select,has_table_privilege(current_user,c.oid,'INSERT') AS runtime_insert,has_table_privilege(current_user,c.oid,'UPDATE') AS runtime_update,has_table_privilege(current_user,c.oid,'DELETE') AS runtime_delete,has_table_privilege('anon',c.oid,'SELECT') AS anon_select,has_table_privilege('authenticated',c.oid,'SELECT') AS browser_select FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace WHERE n.nspname IN ('app','ref') AND c.relkind IN ('r','p') ORDER BY n.nspname,c.relname");
await Probe("indexes", "SELECT schemaname,tablename,indexname,indexdef FROM pg_indexes WHERE schemaname IN ('app','ref') ORDER BY schemaname,tablename,indexname");
await Probe("constraints", "SELECT n.nspname AS schema,c.relname AS table_name,k.conname,k.contype,pg_get_constraintdef(k.oid) AS definition FROM pg_constraint k JOIN pg_class c ON c.oid=k.conrelid JOIN pg_namespace n ON n.oid=c.relnamespace WHERE n.nspname IN ('app','ref') ORDER BY n.nspname,c.relname,k.conname");
await Probe("default_privileges", "SELECT defaclrole::regrole::text,defaclnamespace::regnamespace::text,defaclobjtype::text,defaclacl::text FROM pg_default_acl ORDER BY 1,2,3");
await Probe("policies", "SELECT schemaname,tablename,policyname,roles,cmd,qual,with_check FROM pg_policies WHERE schemaname IN ('app','ref','storage') ORDER BY schemaname,tablename,policyname");
await Probe("function_privileges", "SELECT n.nspname AS schema,p.proname,p.prosecdef,has_function_privilege('anon',p.oid,'EXECUTE') AS anon_execute,has_function_privilege('authenticated',p.oid,'EXECUTE') AS browser_execute,has_function_privilege(current_user,p.oid,'EXECUTE') AS runtime_execute FROM pg_proc p JOIN pg_namespace n ON n.oid=p.pronamespace WHERE n.nspname IN ('app','ref') ORDER BY n.nspname,p.proname");
await Probe("sequence_privileges", "SELECT n.nspname AS schema,c.relname,has_sequence_privilege(current_user,c.oid,'USAGE') AS runtime_usage,has_sequence_privilege('anon',c.oid,'USAGE') AS anon_usage,has_sequence_privilege('authenticated',c.oid,'USAGE') AS browser_usage FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace WHERE c.relkind='S' AND n.nspname IN ('app','ref') ORDER BY 1,2");
await Probe("schema_privileges", "SELECT nspname,has_schema_privilege(current_user,oid,'CREATE') AS runtime_create,has_schema_privilege(current_user,oid,'USAGE') AS runtime_usage,has_schema_privilege('anon',oid,'USAGE') AS anon_usage,has_schema_privilege('authenticated',oid,'USAGE') AS browser_usage FROM pg_namespace WHERE nspname IN ('app','ref','public','storage') ORDER BY 1");
await Probe("table_statistics", "SELECT schemaname,relname,n_live_tup,n_dead_tup,seq_scan,idx_scan,last_analyze,last_autoanalyze FROM pg_stat_user_tables WHERE schemaname IN ('app','ref') ORDER BY 1,2");
await Probe("index_statistics", "SELECT schemaname,relname,indexrelname,idx_scan,pg_relation_size(indexrelid) AS bytes FROM pg_stat_user_indexes WHERE schemaname IN ('app','ref') ORDER BY 1,2,3");
await Probe("storage_buckets", "SELECT id,public,file_size_limit,allowed_mime_types FROM storage.buckets ORDER BY id");
await Probe("migration_history", "SELECT version FROM supabase_migrations.schema_migrations ORDER BY version");
await Probe("enabled_extensions", "SELECT extname,extversion FROM pg_extension ORDER BY extname");
await Probe("transaction_metadata", "SELECT count(*) AS visible_active_transactions,max(clock_timestamp()-xact_start)::text AS oldest_visible_transaction FROM pg_stat_activity WHERE datname=current_database() AND xact_start IS NOT NULL AND pid<>pg_backend_pid()");
// Exact default-filter SQL from the existing public TROVE analysis method, not
// a hypothetical simplified index query. No EXPLAIN ANALYZE of write statements.
var trove = File.ReadAllText(Path.Combine(repo,"apps/api/TroveAnalyticsEndpoints.cs"));
var browse = trove.IndexOf("private static async Task<IResult> BrowseAsync", StringComparison.Ordinal);
var match = Regex.Match(trove[browse..], "const string sql = \"\"\"(?<sql>[\\s\\S]+?)\"\"\";");
if (!match.Success) throw new InvalidOperationException("Default public analytical query source changed; inspect it before running.");
await Probe("trove_browse_actual_plan", "EXPLAIN (ANALYZE, BUFFERS, FORMAT JSON) " + match.Groups["sql"].Value, command => {
    foreach (var name in new[]{"q","pattern","category","availability","seller","locality","attribute"}) command.Parameters.Add(name,NpgsqlDbType.Text).Value=DBNull.Value;
    foreach (var name in new[]{"min","max"}) command.Parameters.Add(name,NpgsqlDbType.Numeric).Value=DBNull.Value;
});
await Probe("storage_policies_catalog", "SELECT policyname,cmd,roles,qual,with_check FROM pg_policies WHERE schemaname='storage' ORDER BY tablename,policyname");
await Probe("views_and_materialized_views", "SELECT n.nspname,c.relname,c.relkind FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace WHERE n.nspname IN ('app','ref') AND c.relkind IN ('v','m') ORDER BY 1,2");
string Constant(Type type, string name) => (string)(type.GetField(name, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)?.GetRawConstantValue() ?? throw new InvalidOperationException("Query constant changed; review source."));
// Invoke only the actual pure filter builder; no API entrypoint or worker runs.
var forgeType = typeof(Conflumix.Api.TaskDiscoveryEndpoints);
await Probe("forge_discovery_default_actual_plan", "EXPLAIN (ANALYZE, BUFFERS, FORMAT JSON) SELECT " + Constant(forgeType,"Projection") + Constant(forgeType,"From") + " WHERE " + Constant(forgeType,"PublicWhere") + " AND " + Conflumix.Api.GeographicScope.Predicate("t",true) + " ORDER BY t.published_at DESC,t.id LIMIT 6 OFFSET 0", command => {
    command.Parameters.AddWithValue("auth", ""); command.Parameters.Add("geo",NpgsqlDbType.Uuid).Value=DBNull.Value;
});
var havenType = typeof(Conflumix.Api.HavenNeedEndpoints);
var havenSource = await File.ReadAllTextAsync(Path.Combine(repo,"apps/api/HavenNeedEndpoints.cs"));
var havenTail = Regex.Match(havenSource,"var where=Eligible\\+\" AND \"\\+GeographicScope.Predicate\\(\"n\"\\)\\+\"(?<tail>[^\"]+)\";");
if (!havenTail.Success) throw new InvalidOperationException("HAVEN default filter changed; review source.");
await Probe("haven_discovery_default_actual_plan", "EXPLAIN (ANALYZE, BUFFERS, FORMAT JSON) SELECT ("+Constant(havenType,"Projection")+")::text"+Constant(havenType,"Joins")+" WHERE "+Constant(havenType,"Eligible")+" AND "+Conflumix.Api.GeographicScope.Predicate("n")+havenTail.Groups["tail"].Value+" ORDER BY CASE WHEN n.urgency='urgent' THEN 0 ELSE 1 END,n.published_at DESC,n.id DESC LIMIT 24 OFFSET @offset", command => {
    foreach(var name in new[]{"geo","category","locality"})command.Parameters.Add(name,NpgsqlDbType.Uuid).Value=DBNull.Value;
    foreach(var name in new[]{"search","urgency","status","cause","resource","marketplace"})command.Parameters.AddWithValue(name,"");
    foreach(var name in new[]{"pattern","causePattern","resourcePattern"})command.Parameters.AddWithValue(name,"%%");
    command.Parameters.AddWithValue("offset",0);
    // Matches the public endpoint's transaction-local RLS context; rolled back.
    using var context = new NpgsqlCommand("SELECT set_config('app.haven_public','on',true)", command.Connection, command.Transaction);
    context.ExecuteScalar();
});
var relayType=typeof(Conflumix.Api.ReuseDiscoveryEndpoints);
var relaySource=await File.ReadAllTextAsync(Path.Combine(repo,"apps/api/ReuseDiscoveryEndpoints.cs"));
var relayParts=Regex.Match(relaySource,"const string sql=\"\"\"(?<start>[\\s\\S]+?)\"\"\"\\+\"\\\\n\"\\+Eligible\\+\"\\\\n\"\\+\"\"\"(?<end>[\\s\\S]+?)\"\"\";");
if(!relayParts.Success)throw new InvalidOperationException("RELAY discovery query changed; inspect source.");
var relaySql=relayParts.Groups["start"].Value+"\n"+Constant(relayType,"Eligible")+"\n"+relayParts.Groups["end"].Value;
relaySql=Conflumix.Api.GeographicScope.InsertPredicate(relaySql,"and (@locality is null or locality.name=@locality or l.community_city=@locality or l.community_area=@locality)","l");
relaySql=Conflumix.Api.SpecificationRange.Insert(relaySql,"and (@locality is null or locality.name=@locality or l.community_city=@locality or l.community_area=@locality)",Conflumix.Api.SpecificationRange.Reuse("l"));
await Probe("relay_discovery_default_actual_plan","EXPLAIN (ANALYZE, BUFFERS, FORMAT JSON) "+relaySql,command=>{
    foreach(var name in new[]{"q","pattern","category","pathway","region","city","condition","classification","seller_type","locality","availability","attribute","attribute_pattern","attribute_id","attribute_value","brand","model","brand_pattern","model_pattern"})command.Parameters.Add(name,NpgsqlDbType.Text).Value=DBNull.Value;
    foreach(var name in new[]{"min","max"})command.Parameters.Add(name,NpgsqlDbType.Numeric).Value=DBNull.Value;
    command.Parameters.Add("negotiable",NpgsqlDbType.Boolean).Value=DBNull.Value;
    command.Parameters.AddWithValue("reduced",false);command.Parameters.AddWithValue("sort","newest");command.Parameters.AddWithValue("offset",0);command.Parameters.AddWithValue("size",12);
    var query=new Microsoft.AspNetCore.Http.DefaultHttpContext().Request.Query;
    Conflumix.Api.GeographicScope.Bind(query,command);Conflumix.Api.SpecificationRange.Bind(query,command);
});
Directory.CreateDirectory(Path.GetDirectoryName(output)!);
await File.WriteAllTextAsync(output, JsonSerializer.Serialize(new {
    measuredUtc = DateTimeOffset.UtcNow, connectionBudget = 1, temporaryDataSource = true,
    configuredSslMode = options.SslMode.ToString(), strictTls,
    connectionAcquisitionMs = acquisition, processWorkingSetBytes = Environment.WorkingSet,
    safety = "Restricted role, TLS/session endpoint preserved, one connection, 3s statement and 500ms lock bounds; all transactions READ ONLY and rolled back.",
    providerMetadata, probes
},new JsonSerializerOptions{WriteIndented=true}));
Console.WriteLine("Redacted read-only audit saved; no business rows, credentials or tokens exported.");
