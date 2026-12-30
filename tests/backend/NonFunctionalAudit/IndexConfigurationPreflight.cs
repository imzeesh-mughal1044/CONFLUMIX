using System.Diagnostics;
using System.Text.Json;
using Npgsql;

// Configuration03 only. No DDL, role change, history repair or business write.
internal static class IndexConfigurationPreflight
{
    public static async Task Run(NpgsqlConnectionStringBuilder settings,string output)
    {
        if(settings.SslMode!=SslMode.VerifyFull||string.IsNullOrWhiteSpace(settings.RootCertificate))
            throw new InvalidOperationException("Existing VerifyFull and approved CA required.");
        using var deadline=new CancellationTokenSource(TimeSpan.FromMinutes(2));var ct=deadline.Token;
        var evidence=new Dictionary<string,JsonElement>();var blockers=new List<string>();
        await using var source=new NpgsqlDataSourceBuilder(settings.ConnectionString).Build();
        await using var connection=await source.OpenConnectionAsync(ct);
        await using var tx=await connection.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead,ct);
        try {
            await using(var guard=new NpgsqlCommand("SET TRANSACTION READ ONLY; SET LOCAL statement_timeout='3s'; SET LOCAL lock_timeout='500ms'",connection,tx))await guard.ExecuteNonQueryAsync(ct);
            async Task Query(string name,string sql) {
                await using var q=new NpgsqlCommand(sql,connection,tx);
                var text=(string)(await q.ExecuteScalarAsync(ct))!;
                using var json=JsonDocument.Parse(text);evidence[name]=json.RootElement.Clone();
            }
            await Query("identity_and_visibility","""
                SELECT json_build_object('restricted',NOT r.rolsuper AND NOT r.rolbypassrls AND NOT r.rolcreatedb AND NOT r.rolcreaterole
                  AND pg_has_role(current_user,'conflumix_app','MEMBER'),
                  'canActAsIndexOwner',pg_has_role(current_user,c.relowner,'USAGE'),
                  'readAllStats',pg_has_role(current_user,'pg_read_all_stats','MEMBER'),
                  'serverVersion',current_setting('server_version'),
                  'historyTableVisible',EXISTS(SELECT 1 FROM pg_class h JOIN pg_namespace n ON n.oid=h.relnamespace WHERE n.nspname='supabase_migrations' AND h.relname='schema_migrations'),
                  'historySelectGranted',COALESCE((SELECT has_table_privilege(current_user,h.oid,'SELECT') FROM pg_class h JOIN pg_namespace n ON n.oid=h.relnamespace WHERE n.nspname='supabase_migrations' AND h.relname='schema_migrations'),false))::text
                FROM pg_roles r CROSS JOIN pg_class c WHERE r.rolname=current_user AND c.oid='app.promotion'::regclass
                """);
            if(!evidence["identity_and_visibility"].GetProperty("restricted").GetBoolean())throw new InvalidOperationException("Restricted identity required.");
            await Query("indexes","""
                SELECT COALESCE(json_agg(row_to_json(x) ORDER BY x.name),'[]')::text FROM (
                 SELECT c.relname name,pg_get_indexdef(c.oid) definition,i.indrelid='app.promotion'::regclass correct_table,
                  c.relkind::text kind,t.relkind::text table_kind,am.amname method,c.reloptions storage_options,c.reltablespace tablespace,
                  i.indisvalid valid,i.indisready ready,i.indislive live,i.indisunique unique_index,i.indisprimary primary_index,
                  i.indisexclusion exclusion_index,i.indisreplident replica_identity,i.indnullsnotdistinct nulls_not_distinct,
                  i.indkey::text keys,i.indclass::text opclasses,i.indcollation::text collations,i.indoption::text ordering,
                  i.indnkeyatts key_count,i.indnatts attribute_count,pg_get_expr(i.indpred,i.indrelid) predicate,
                  pg_get_expr(i.indexprs,i.indrelid) expressions,pg_relation_size(c.oid) bytes,
                  EXISTS(SELECT 1 FROM pg_constraint WHERE conindid=c.oid) constraint_dependency,
                  EXISTS(SELECT 1 FROM pg_inherits WHERE inhrelid IN(c.oid,t.oid) OR inhparent IN(c.oid,t.oid)) partition_dependency,
                  (SELECT count(*) FROM pg_depend d WHERE d.refclassid='pg_class'::regclass AND d.refobjid=c.oid) incoming_dependencies
                 FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace JOIN pg_index i ON i.indexrelid=c.oid
                 JOIN pg_class t ON t.oid=i.indrelid JOIN pg_am am ON am.oid=c.relam
                 WHERE n.nspname='app' AND c.relname IN('idx_promotion_store_enabled','ix_promotion_store_schedule')) x
                """);
            var indexes=evidence["indexes"].EnumerateArray().ToArray();
            if(indexes.Length!=2)blockers.Add("Both reviewed indexes must exist.");
            else {
                foreach(var i in indexes) {
                    foreach(var flag in new[]{"correct_table","valid","ready","live"})if(!i.GetProperty(flag).GetBoolean())blockers.Add("Required index state differs: "+flag);
                    foreach(var flag in new[]{"unique_index","primary_index","exclusion_index","replica_identity","constraint_dependency","partition_dependency"})if(i.GetProperty(flag).GetBoolean())blockers.Add("Unexpected dependency or semantics: "+flag);
                    if(i.GetProperty("incoming_dependencies").GetInt64()!=0)blockers.Add("Incoming dependencies present.");
                    if(i.GetProperty("kind").GetString()!="i"||i.GetProperty("table_kind").GetString()!="r"||i.GetProperty("method").GetString()!="btree"||i.GetProperty("key_count").GetInt32()!=4||i.GetProperty("attribute_count").GetInt32()!=4)blockers.Add("Reviewed ordinary four-key B-tree shape changed.");
                    if(i.GetProperty("keys").GetString()!="2 8 6 7"||i.GetProperty("opclasses").GetString()!="10065 10003 3122 3122"||i.GetProperty("collations").GetString()!="0 0 0 0"||i.GetProperty("ordering").GetString()!="0 0 0 0")blockers.Add("Metadata differs from reviewed proposal.");
                    foreach(var field in new[]{"predicate","expressions","storage_options"})if(i.GetProperty(field).ValueKind!=JsonValueKind.Null)blockers.Add("Reviewed null metadata changed: "+field);
                }
                foreach(var field in new[]{"keys","opclasses","collations","ordering","predicate","expressions","storage_options","tablespace","nulls_not_distinct"})
                    if(indexes[0].GetProperty(field).GetRawText()!=indexes[1].GetProperty(field).GetRawText())blockers.Add("Index equivalence differs: "+field);
            }
            await Query("constraints","""
                SELECT COALESCE(json_agg(row_to_json(x) ORDER BY x.name),'[]')::text FROM
                 (SELECT conname name,contype::text type,convalidated validated,pg_get_constraintdef(oid) definition
                  FROM pg_constraint WHERE conrelid='app.promotion'::regclass) x
                """);
            await Query("counts","""
                SELECT json_build_object('appRefIndexes',count(*) FILTER(WHERE n.nspname IN('app','ref')),
                  'nonSystemIndexes',count(*) FILTER(WHERE n.nspname NOT LIKE 'pg_%' AND n.nspname<>'information_schema'))::text
                FROM pg_index i JOIN pg_class c ON c.oid=i.indexrelid JOIN pg_namespace n ON n.oid=c.relnamespace
                """);
            await Query("maintenance_observation","""
                SELECT json_build_object('indexBuildProgressRows',(SELECT count(*) FROM pg_stat_progress_create_index),
                 'targetNonDmlLocks',(SELECT count(*) FROM pg_locks WHERE relation IN('app.promotion'::regclass,
                  to_regclass('app.idx_promotion_store_enabled'),to_regclass('app.ix_promotion_store_schedule'))
                  AND pid<>pg_backend_pid() AND mode NOT IN('AccessShareLock','RowShareLock','RowExclusiveLock')),
                 'ungrantedTargetLocks',(SELECT count(*) FROM pg_locks WHERE relation IN('app.promotion'::regclass,
                  to_regclass('app.idx_promotion_store_enabled'),to_regclass('app.ix_promotion_store_schedule')) AND NOT granted))::text
                """);
            foreach(var field in new[]{"indexBuildProgressRows","targetNonDmlLocks","ungrantedTargetLocks"})if(evidence["maintenance_observation"].GetProperty(field).GetInt64()!=0)blockers.Add("Maintenance conflict observed: "+field);
            const string predicate="SELECT id FROM app.promotion WHERE store_id='00000000-0000-0000-0000-000000000000'::uuid AND enabled AND start_date<=CURRENT_DATE AND end_date>=CURRENT_DATE";
            await Query("retained_plan","EXPLAIN (ANALYZE,FORMAT JSON) "+predicate);
            if(!evidence["retained_plan"].GetRawText().Contains("ix_promotion_store_schedule",StringComparison.Ordinal))blockers.Add("Retained index not selected in expected predicate plan.");
            var samples=new List<double>();
            for(var i=0;i<5;i++){await using var q=new NpgsqlCommand(predicate,connection,tx);var watch=Stopwatch.StartNew();await q.ExecuteScalarAsync(ct);samples.Add(watch.Elapsed.TotalMilliseconds);}
            evidence["promotion_client_samples_ms"]=JsonSerializer.SerializeToElement(samples);
        }finally{await tx.RollbackAsync(CancellationToken.None);}
        var report=new{utc=DateTimeOffset.UtcNow,scope="Restricted VerifyFull; repeatable-read READ ONLY; rolled back; no DDL/history/business writes.",
            catalogPreflightPassed=blockers.Count==0,blockers,evidence,
            executionReady=false,remainingPrerequisites=new[]{"This restricted diagnostic is not a maintenance session; do not expand the application identity. MCP maintenance availability is verified separately.","No established approved nontransactional DDL/history reconciliation procedure found; obtain approval before DDL.","Restricted point-in-time lock/progress metadata is not a coordinated no-concurrent-DDL window or full privileged activity audit."}};
        await File.WriteAllTextAsync(output,JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true}),ct);
        Console.WriteLine(JsonSerializer.Serialize(new{catalogPreflightPassed=blockers.Count==0,executionReady=false,blockers}));
        if(blockers.Count!=0)Environment.ExitCode=1;
    }
}
