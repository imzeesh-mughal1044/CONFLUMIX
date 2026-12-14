#nullable enable
using System.Reflection;
using Conflumix.Api;
using Microsoft.Extensions.Configuration;
using Npgsql;

// Runs production selection helpers inside one rolled-back transaction. Never creates accounts or commits fixtures.
internal static class EnhancementDatabaseChecks
{
    public static async Task Run()
    {
        var config=new ConfigurationBuilder().AddUserSecrets("358379f0-303c-4c1f-93b2-43f9d9d8cb9e").AddEnvironmentVariables().Build();
        await using var c=new NpgsqlConnection(config.GetConnectionString("Conflumix"));await c.OpenAsync();
        await using var tx=await c.BeginTransactionAsync();await using var q=c.CreateCommand();q.Transaction=tx;
        q.CommandText="SELECT current_user";if((string)(await q.ExecuteScalarAsync())! != "conflumix_api_login")throw new Exception("Restricted API role required");
        q.CommandText="SELECT id FROM app.app_user WHERE status='active' ORDER BY id LIMIT 3";
        var people=new List<Guid>();await using(var r=await q.ExecuteReaderAsync())while(await r.ReadAsync())people.Add(r.GetGuid(0));
        if(people.Count<3)throw new Exception("Three existing active identities are required for isolated transaction fixtures");
        var owner=people[0];var solver=people[1];var other=people[2];var task=Guid.NewGuid();var proposal=Guid.NewGuid();var competitor=Guid.NewGuid();var offer=Guid.NewGuid();
        q.Parameters.AddWithValue("owner",owner);q.Parameters.AddWithValue("solver",solver);q.Parameters.AddWithValue("other",other);q.Parameters.AddWithValue("task",task);q.Parameters.AddWithValue("proposal",proposal);q.Parameters.AddWithValue("competitor",competitor);q.Parameters.AddWithValue("offer",offer);
        q.CommandText="""
            INSERT INTO app.task(id,owner_user_id,title,slug,description,expected_outcome,budget_type,budget_amount,deadline,status,published_at,pricing_contract_version)
            VALUES(@task,@owner,'Rolled-back FORGE agreement verification',@task::text,'Transactional verification fixture; never committed.','A verified persisted agreement','fixed',5000,now()+interval '10 days','receiving_proposals',now(),1);
            INSERT INTO app.task_proposal(id,task_id,solver_user_id,approach,proposed_compensation,status,submitted_at,pricing_mode,offered_amount,minimum_amount,preferred_amount,maximum_amount)
            VALUES(@proposal,@task,@solver,'Transactional verification fixture.',7500,'pending_confirmation',now(),'range',5000,6000,7500,9000);
            INSERT INTO app.task_proposal(id,task_id,solver_user_id,approach,proposed_compensation,status,submitted_at)
            VALUES(@competitor,@task,@other,'Competing proposal remains eligible until agreement.',5000,'pending',now());
            INSERT INTO app.forge_price_confirmation(id,proposal_id,amount,proposed_by) VALUES(@offer,@proposal,7000,@owner);
            """;
        await q.ExecuteNonQueryAsync();
        int checks=0;
        async Task AssertScalar(string sql,object expected){q.CommandText=sql;var actual=await q.ExecuteScalarAsync();if(!Equals(actual,expected))throw new Exception("Enhancement transactional assertion failed: "+sql.Split(' ')[0]);checks++;}
        async Task RejectSql(string sql,string state){await tx.SaveAsync("expected_failure");q.CommandText=sql;try{await q.ExecuteNonQueryAsync();throw new Exception("Expected database guard did not reject the fixture");}catch(PostgresException e)when(e.SqlState==state){checks++;await tx.RollbackAsync("expected_failure");}}
        await AssertScalar("SELECT count(*) FROM app.task_assignment WHERE task_id=@task",0L);
        await AssertScalar("SELECT status FROM app.task_proposal WHERE id=@competitor","pending");
        await RejectSql("INSERT INTO app.task_proposal(task_id,solver_user_id,approach,status) VALUES(@task,@solver,'Duplicate open proposal','pending')","23505");
        await RejectSql("UPDATE app.task_proposal SET minimum_amount=8000 WHERE id=@proposal","23514");
        // Declining never selects/rejects a competitor. Roll this branch back, then test acceptance.
        await tx.SaveAsync("decline_branch");
        q.CommandText="UPDATE app.forge_price_confirmation SET status='declined',decided_at=now() WHERE id=@offer; UPDATE app.task_proposal SET status='withdrawn',withdrawn_at=now() WHERE id=@proposal;";await q.ExecuteNonQueryAsync();
        await AssertScalar("SELECT count(*) FROM app.task_assignment WHERE task_id=@task",0L);await AssertScalar("SELECT status FROM app.task_proposal WHERE id=@competitor","pending");
        await tx.RollbackAsync("decline_branch");
        q.CommandText="UPDATE app.forge_price_confirmation SET status='accepted',decided_at=now() WHERE id=@offer";await q.ExecuteNonQueryAsync();
        async Task<object> Call(string method,params object?[] args){var m=typeof(TaskProposalEndpoints).GetMethod(method,BindingFlags.NonPublic|BindingFlags.Static)!;var pending=(Task)m.Invoke(null,args)!;await pending;return pending.GetType().GetProperty("Result")?.GetValue(pending)??new object();}
        var lockedTask=await Call("LockedTask",c,tx,task,CancellationToken.None);var lockedProposal=await Call("LockedProposal",c,tx,proposal,CancellationToken.None);
        await Call("FinalizeSelection",c,tx,lockedTask,lockedProposal,7000m,offer,solver,CancellationToken.None);
        await AssertScalar("SELECT status FROM app.task_proposal WHERE id=@proposal","accepted");await AssertScalar("SELECT status FROM app.task_proposal WHERE id=@competitor","rejected");
        await AssertScalar("SELECT status FROM app.task WHERE id=@task","solver_selected");await AssertScalar("SELECT agreed_compensation FROM app.task_assignment WHERE task_id=@task",7000m);
        await AssertScalar("SELECT offered_amount FROM app.task_assignment WHERE task_id=@task",5000m);await AssertScalar("SELECT price_confirmation_id FROM app.task_assignment WHERE task_id=@task",offer);
        await AssertScalar("SELECT count(*) FROM app.notification WHERE entity_id=@competitor AND type_code='proposal_rejected'",1L);
        await AssertScalar("SELECT count(*) FROM app.notification n JOIN app.task_assignment a ON a.id=n.entity_id WHERE a.task_id=@task AND n.recipient_user_id=@solver AND n.type_code='proposal_selected'",1L);
        await RejectSql("UPDATE app.task_assignment SET agreed_compensation=8000 WHERE task_id=@task","23514");
        await RejectSql("INSERT INTO app.task_assignment(task_id,proposal_id,owner_user_id,solver_user_id,status) VALUES(@task,@proposal,@owner,@solver,'active')","23505");
        // Only FORGE permits text-only reviews; repeated submissions remain guarded.
        q.CommandText="UPDATE app.task_assignment SET status='completed',ended_at=now() WHERE task_id=@task;UPDATE app.task SET status='completed' WHERE id=@task;INSERT INTO app.review(author_user_id,subject_user_id,mode,task_id,rating,comment,status) VALUES(@solver,@owner,'forge',@task,NULL,'Text-only solver feedback','published');";await q.ExecuteNonQueryAsync();
        await AssertScalar("SELECT count(*) FROM app.review WHERE task_id=@task AND rating IS NULL AND status='published'",1L);
        await RejectSql("INSERT INTO app.review(author_user_id,subject_user_id,mode,task_id,rating,comment,status) VALUES(@owner,@solver,'forge',@task,NULL,' ','published')","23514");
        await RejectSql("INSERT INTO app.review(author_user_id,subject_user_id,mode,task_id,rating,comment,status) VALUES(@solver,@owner,'forge',@task,5,'Duplicate','published')","23505");
        await RejectSql("INSERT INTO app.review(author_user_id,subject_user_id,mode,task_id,rating,comment,status) VALUES(@owner,@solver,'reuse',@task,NULL,'Invalid other-mode rating','pending')","23514");
        // UUID-keyed role rows coexist; adding a second role must not rewrite the first or grant seller status.
        await tx.SaveAsync("role_coexistence");
        q.CommandText="SELECT COALESCE(jsonb_object_agg(role,md5(to_jsonb(f)::text)),'{}'::jsonb)::text FROM app.forge_role_profile f WHERE user_id=@owner";
        var originalRoles=(string)(await q.ExecuteScalarAsync())!;
        var oldRoles=System.Text.Json.JsonSerializer.Deserialize<Dictionary<string,string>>(originalRoles)!;
        q.CommandText="SELECT count(*) FROM app.seller_profile WHERE user_id=@owner";var sellersBefore=(long)(await q.ExecuteScalarAsync())!;
        q.CommandText="INSERT INTO app.forge_role_profile(user_id,role) VALUES(@owner,'publisher'),(@owner,'solver') ON CONFLICT(user_id,role) DO NOTHING;";await q.ExecuteNonQueryAsync();
        await AssertScalar("SELECT count(*) FROM app.forge_role_profile WHERE user_id=@owner",2L);
        await AssertScalar("SELECT count(*) FROM app.seller_profile WHERE user_id=@owner",sellersBefore);
        q.Parameters.AddWithValue("oldRoles",oldRoles.Keys.ToArray());
        await AssertScalar("SELECT COALESCE(jsonb_object_agg(role,md5(to_jsonb(f)::text)),'{}'::jsonb)::text FROM app.forge_role_profile f WHERE user_id=@owner AND role=ANY(@oldRoles)",originalRoles);
        await tx.RollbackAsync("role_coexistence");
        await tx.RollbackAsync();
        Console.WriteLine($"PASS: {checks} restricted-role hosted transaction checks, production final-selection helper, decline branch, duplicate/immutable guards, independent role coexistence without seller grant, notification recipients and FORGE-only optional rating. ALL fixtures rolled back. HTTP authentication/concurrent requests are separate acceptance tests.");
    }
}
