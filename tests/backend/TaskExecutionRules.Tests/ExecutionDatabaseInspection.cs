using Microsoft.Extensions.Configuration;
using Npgsql;
using System.Text.Json;

internal static class ExecutionDatabaseInspection
{
    public static async Task RunConstraints()
    {
        var config=new ConfigurationBuilder().AddUserSecrets("358379f0-303c-4c1f-93b2-43f9d9d8cb9e").AddEnvironmentVariables().Build();
        try
        {
            await using var connection=new NpgsqlConnection(config.GetConnectionString("Conflumix"));
            await connection.OpenAsync();
            await using var command=connection.CreateCommand();
            command.CommandText="SELECT current_user";
            if((string)(await command.ExecuteScalarAsync())! != "conflumix_api_login")
                throw new InvalidOperationException("The actual restricted API connection is required.");
            command.CommandText=await File.ReadAllTextAsync(Path.Combine("tests","integration","forge_execution_constraints.sql"));
            command.CommandTimeout=30;
            var passed=false;
            await using var reader=await command.ExecuteReaderAsync();
            do
            {
                while(await reader.ReadAsync())
                {
                    if(reader.FieldCount==4 && reader.GetName(0)=="fixture_role")
                    {
                        passed=reader.GetString(0)=="conflumix_api_login" && reader.GetString(1)=="PASS";
                        Console.WriteLine($"restricted_role={reader.GetString(0)}; result={reader.GetString(1)}; integrity_checks={reader.GetInt32(2)}");
                    }
                }
            } while(await reader.NextResultAsync());
            if(!passed)throw new InvalidOperationException("No passing constraint result returned.");
            Console.WriteLine("SQL fixtures rolled back; no Storage object created. Authenticated API acceptance remains separate.");
        }
        catch(PostgresException e){Console.WriteLine($"Constraint verification failed: SQLSTATE {e.SqlState}");Environment.ExitCode=1;}
        catch(Exception e){Console.WriteLine($"Constraint verification unavailable: {e.GetType().Name}");Environment.ExitCode=1;}
    }

    public static async Task Run()
    {
        var config=new ConfigurationBuilder().AddUserSecrets("358379f0-303c-4c1f-93b2-43f9d9d8cb9e").AddEnvironmentVariables().Build();
        try
        {
            await using var c=new NpgsqlConnection(config.GetConnectionString("Conflumix"));await c.OpenAsync();await using var tx=await c.BeginTransactionAsync();
            await using var q=c.CreateCommand();q.Transaction=tx;q.CommandText="SET TRANSACTION READ ONLY";await q.ExecuteNonQueryAsync();
            foreach(var sql in new[]{
                "SELECT current_user AS runtime_role",
                "SELECT table_name,column_name,data_type FROM information_schema.columns WHERE table_schema='app' AND table_name IN ('task_submission','task_revision','task_completion','task_attachment','task_assignment','review') ORDER BY table_name,ordinal_position",
                "SELECT c.relname,has_table_privilege(current_user,c.oid,'SELECT') AS can_select,has_table_privilege(current_user,c.oid,'INSERT') AS can_insert,has_table_privilege(current_user,c.oid,'UPDATE') AS can_update FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace WHERE n.nspname='app' AND c.relname IN ('task_submission','task_revision','task_completion','task_activity','review') ORDER BY c.relname",
                "SELECT a.id AS assignment_id,a.task_id,a.proposal_id,a.owner_user_id,a.solver_user_id,a.status AS assignment_status,t.status AS task_status,p.status AS proposal_status FROM app.task_assignment a JOIN app.task t ON t.id=a.task_id JOIN app.task_proposal p ON p.id=a.proposal_id ORDER BY a.assigned_at DESC LIMIT 5",
                "SELECT code FROM ref.notification_type WHERE code IN ('proposal_received','proposal_selected','proposal_withdrawn','proposal_rejected','submission_received','revision_requested','task_completed') ORDER BY code",
                "SELECT to_regclass('app.user_skill') AS normalized_profile_skill_source"
                ,"SELECT column_name,data_type FROM information_schema.columns WHERE table_schema='app' AND table_name='notification' AND column_name IN ('mode','priority','dedupe_key','metadata') ORDER BY column_name"
                ,"SELECT c.relname AS table_name,con.conname,con.contype,con.convalidated,pg_get_constraintdef(con.oid) AS definition FROM pg_constraint con JOIN pg_class c ON c.oid=con.conrelid JOIN pg_namespace n ON n.oid=c.relnamespace WHERE n.nspname='app' AND c.relname IN ('task_assignment','task_submission','task_revision','task_attachment','task_completion','review') ORDER BY c.relname,con.conname"
                ,"SELECT 'duplicate_assignment_tasks' AS check_name,count(*) AS invalid_rows FROM (SELECT task_id FROM app.task_assignment GROUP BY task_id HAVING count(*)>1) duplicates UNION ALL SELECT 'missing_assignment_accounts',count(*) FROM app.task_assignment a LEFT JOIN app.app_user owner ON owner.id=a.owner_user_id LEFT JOIN app.app_user solver ON solver.id=a.solver_user_id WHERE owner.id IS NULL OR solver.id IS NULL UNION ALL SELECT 'missing_assignment_profiles',count(*) FROM app.task_assignment a LEFT JOIN app.user_profile owner ON owner.user_id=a.owner_user_id LEFT JOIN app.user_profile solver ON solver.user_id=a.solver_user_id WHERE owner.user_id IS NULL OR solver.user_id IS NULL"
                ,"SELECT u.id,u.status,u.auth_user_id IS NOT NULL AS auth_linked FROM app.app_user u WHERE u.id IN (SELECT owner_user_id FROM app.task_assignment UNION SELECT solver_user_id FROM app.task_assignment) ORDER BY u.id"
                ,"SELECT 'assignment_participants' AS check_name,count(*) AS invalid_rows FROM app.task_assignment a JOIN app.task t ON t.id=a.task_id JOIN app.task_proposal p ON p.id=a.proposal_id WHERE a.task_id<>p.task_id OR a.owner_user_id<>t.owner_user_id OR a.solver_user_id<>p.solver_user_id UNION ALL SELECT 'submission_assignment',count(*) FROM app.task_submission s JOIN app.task_assignment a ON a.id=s.assignment_id WHERE s.task_id<>a.task_id UNION ALL SELECT 'revision_submission',count(*) FROM app.task_revision r JOIN app.task_submission s ON s.id=r.submission_id WHERE r.task_id<>s.task_id"
                ,"SELECT rolname,has_schema_privilege(rolname,'app','USAGE') AS app_schema_usage,has_table_privilege(rolname,'app.task_submission','SELECT') AS private_submission_select,has_table_privilege(rolname,'app.task_activity','SELECT') AS private_activity_select FROM pg_roles WHERE rolname IN ('anon','authenticated')"
            })
            {
                q.CommandText=sql;await using var r=await q.ExecuteReaderAsync();var rows=new List<Dictionary<string,object>>();while(await r.ReadAsync()){var row=new Dictionary<string,object>();for(int i=0;i<r.FieldCount;i++)row[r.GetName(i)]=r.IsDBNull(i)?null:r.GetValue(i);rows.Add(row);}Console.WriteLine(JsonSerializer.Serialize(rows));
            }
            await q.Transaction.SaveAsync("storage_check");
            try{q.CommandText="SELECT id,public,file_size_limit FROM storage.buckets WHERE id='forge-task-attachments'";await using var r=await q.ExecuteReaderAsync();while(await r.ReadAsync())Console.WriteLine($"private_bucket={r.GetString(0)}; public={r.GetBoolean(1)}");}
            catch(PostgresException e){Console.WriteLine($"storage_catalog=UNKNOWN SQLSTATE {e.SqlState}");await tx.RollbackAsync("storage_check");}
            try{q.CommandText="SELECT version FROM supabase_migrations.schema_migrations ORDER BY version";await using var r=await q.ExecuteReaderAsync();while(await r.ReadAsync())Console.WriteLine($"recorded_migration={r.GetString(0)}");}
            catch(PostgresException e){Console.WriteLine($"migration_history=UNKNOWN SQLSTATE {e.SqlState}");}
            await tx.RollbackAsync();
            Console.WriteLine("READ ONLY inspection completed. No DDL, grants, marketplace writes or storage operations executed.");
        }
        catch(PostgresException e){Console.WriteLine($"Inspection unavailable: SQLSTATE {e.SqlState}");Environment.ExitCode=1;}
        catch(Exception e){Console.WriteLine($"Inspection unavailable: {e.GetType().Name}");Environment.ExitCode=1;}
    }
}
