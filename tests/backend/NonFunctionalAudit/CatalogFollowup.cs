using System.Text.Json;
using Npgsql;

internal static class CatalogFollowup
{
    public static async Task Run(NpgsqlConnection connection,string output)
    {
        var results=new List<object>();
        async Task Probe(string name,string sql) {
            await using var tx=await connection.BeginTransactionAsync();
            try {
                await using(var limits=new NpgsqlCommand("SET TRANSACTION READ ONLY; SET LOCAL statement_timeout='3s'; SET LOCAL lock_timeout='500ms'",connection,tx))await limits.ExecuteNonQueryAsync();
                await using var command=new NpgsqlCommand(sql,connection,tx);var rows=new List<Dictionary<string,object?>>();
                await using(var reader=await command.ExecuteReaderAsync())while(await reader.ReadAsync()){
                    if(rows.Count>=1000)throw new InvalidOperationException("Metadata bound exceeded");
                    var row=new Dictionary<string,object?>();for(var i=0;i<reader.FieldCount;i++)row[reader.GetName(i)]=reader.IsDBNull(i)?null:reader.GetValue(i);rows.Add(row);
                }
                results.Add(new{name,status="verified read-only",rows});Console.WriteLine($"{name}: {rows.Count} metadata rows");
            }catch(PostgresException error){results.Add(new{name,status="unavailable to restricted role",sqlState=error.SqlState});}
            finally{await tx.RollbackAsync();}
        }
        await Probe("all_application_schema_privileges","SELECT nspname,has_schema_privilege('anon',oid,'USAGE') anon_usage,has_schema_privilege('authenticated',oid,'USAGE') browser_usage,has_schema_privilege(current_user,oid,'USAGE') runtime_usage,has_schema_privilege(current_user,oid,'CREATE') runtime_create FROM pg_namespace WHERE nspname NOT LIKE 'pg_%' AND nspname<>'information_schema' ORDER BY 1");
        await Probe("public_relation_exposure","SELECT n.nspname,c.relname,c.relkind,c.relrowsecurity,has_table_privilege('anon',c.oid,'SELECT') anon_select,has_table_privilege('authenticated',c.oid,'SELECT') browser_select FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace WHERE n.nspname IN ('public','graphql_public') AND c.relkind IN ('r','p','v','m') ORDER BY 1,2");
        await Probe("public_definer_functions","SELECT n.nspname,p.proname,p.prosecdef,has_function_privilege('anon',p.oid,'EXECUTE') anon_execute,has_function_privilege('authenticated',p.oid,'EXECUTE') browser_execute FROM pg_proc p JOIN pg_namespace n ON n.oid=p.pronamespace WHERE n.nspname IN ('public','graphql_public') AND p.prosecdef ORDER BY 1,2");
        await Probe("promotion_index_dependency_preflight","SELECT c.relname,i.indisvalid,i.indisready,i.indisunique,i.indisreplident,pg_get_indexdef(i.indexrelid) definition,con.conname FROM pg_index i JOIN pg_class c ON c.oid=i.indexrelid LEFT JOIN pg_constraint con ON con.conindid=i.indexrelid WHERE i.indexrelid IN ('app.idx_promotion_store_enabled'::regclass,'app.ix_promotion_store_schedule'::regclass)");
        await Probe("promotion_index_dependencies","SELECT c.relname,d.deptype,pg_describe_object(d.refclassid,d.refobjid,d.refobjsubid) dependency FROM pg_depend d JOIN pg_class c ON c.oid=d.objid WHERE d.classid='pg_class'::regclass AND c.oid IN ('app.idx_promotion_store_enabled'::regclass,'app.ix_promotion_store_schedule'::regclass) ORDER BY 1,2,3");
        await Probe("selectivity_metadata_without_values","SELECT schemaname,tablename,attname,null_frac,n_distinct,avg_width FROM pg_stats WHERE schemaname IN ('app','ref') AND tablename IN ('product_listing','reuse_listing','task','donation_need','promotion') ORDER BY 1,2,3");
        await Probe("statement_statistics_availability","SELECT n.nspname,e.extname FROM pg_extension e JOIN pg_namespace n ON n.oid=e.extnamespace WHERE e.extname='pg_stat_statements'");
        // Existing installed view only; never enable an extension or retain SQL text.
        await Probe("existing_statement_statistics","SELECT queryid,calls,total_exec_time,mean_exec_time,rows FROM extensions.pg_stat_statements WHERE userid=(SELECT oid FROM pg_roles WHERE rolname=current_user) ORDER BY total_exec_time DESC LIMIT 12");
        await File.WriteAllTextAsync(output,JsonSerializer.Serialize(new{utc=DateTimeOffset.UtcNow,safety="One restricted-role connection, read-only bounded transactions rolled back; no SQL text, histogram values or business rows exported.",results},new JsonSerializerOptions{WriteIndented=true}));
    }
}
