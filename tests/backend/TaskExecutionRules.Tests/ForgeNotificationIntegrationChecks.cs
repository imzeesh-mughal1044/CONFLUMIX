#nullable enable
using System.Reflection;
using Conflumix.Api;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;

internal static class ForgeNotificationIntegrationChecks
{
    public static async Task Run()
    {
        var config=new ConfigurationBuilder().AddUserSecrets("358379f0-303c-4c1f-93b2-43f9d9d8cb9e").AddEnvironmentVariables().Build();
        await using var c=new NpgsqlConnection(config.GetConnectionString("Conflumix"));await c.OpenAsync();
        await using var tx=await c.BeginTransactionAsync();await using var q=c.CreateCommand();q.Transaction=tx;
        q.CommandText="SELECT current_user";if((string)(await q.ExecuteScalarAsync())! != "conflumix_api_login")throw new Exception("Restricted role required");
        q.CommandText="SELECT id FROM app.app_user WHERE status='active' ORDER BY id LIMIT 3";
        var users=new List<Guid>();await using(var r=await q.ExecuteReaderAsync())while(await r.ReadAsync())users.Add(r.GetGuid(0));
        if(users.Count<3)throw new Exception("Three existing active fixture participants required");
        var owner=users[0];var solver=users[1];var other=users[2];var task=Guid.NewGuid();var proposal=Guid.NewGuid();var competitor=Guid.NewGuid();var submission=Guid.NewGuid();var completion=Guid.NewGuid();
        q.Parameters.AddWithValue("task",task);q.Parameters.AddWithValue("owner",owner);q.Parameters.AddWithValue("solver",solver);q.Parameters.AddWithValue("other",other);q.Parameters.AddWithValue("proposal",proposal);q.Parameters.AddWithValue("competitor",competitor);
        q.CommandText="""
            INSERT INTO app.task(id,owner_user_id,title,slug,description,expected_outcome,budget_type,budget_amount,deadline,status,published_at,pricing_contract_version)
            VALUES(@task,@owner,'Rolled-back notification verification',@task::text,'Transactional fixture only.','Verify shared notification integration','fixed',5000,now()+interval '10 days','receiving_proposals',now(),1);
            INSERT INTO app.task_proposal(id,task_id,solver_user_id,approach,proposed_compensation,status,submitted_at,pricing_mode,offered_amount)
            VALUES(@proposal,@task,@solver,'Fixture approach',5000,'pending',now(),'offered',5000),(@competitor,@task,@other,'Competing fixture approach',5000,'pending',now(),'offered',5000);
            """;await q.ExecuteNonQueryAsync();
        var ids=new List<Guid>{proposal,competitor,submission,completion};
        int checks=0;
        async Task Check(string sql,object expected){q.CommandText=sql;if(!Equals(await q.ExecuteScalarAsync(),expected))throw new Exception("Notification assertion failed");checks++;}
        async Task Call(Type type,string method,params object?[] args)=>await (Task)type.GetMethod(method,BindingFlags.NonPublic|BindingFlags.Static)!.Invoke(null,args)!;
        async Task Notify(Guid recipient,string code,Guid source)=>await Call(typeof(TaskProposalEndpoints),"Notify",c,tx,recipient,code,"Fixture notification","Rolled-back fixture only.","task_proposal",source,$"/dashboard/tasks/posted/{task}/proposals",CancellationToken.None);
        await Notify(owner,"proposal_received",proposal);await Notify(owner,"proposal_received",proposal);
        await Check("SELECT count(*) FROM app.notification WHERE entity_id=@proposal",1L);
        await Check("SELECT count(*) FROM app.notification WHERE entity_id=@proposal AND recipient_user_id=@owner AND mode='forge' AND dedupe_key='forge:proposal_received:task_proposal:'||@proposal::text",1L);
        q.CommandText="SELECT id,created_at FROM app.notification WHERE entity_id=@proposal";Guid notice;DateTime created;
        await using(var r=await q.ExecuteReaderAsync()){await r.ReadAsync();notice=r.GetGuid(0);created=r.GetDateTime(1);}
        q.Parameters.AddWithValue("notice",notice);q.Parameters.AddWithValue("created",created);
        q.CommandText="UPDATE app.notification SET read_at=now() WHERE id=@notice";await q.ExecuteNonQueryAsync();
        await Notify(owner,"proposal_received",proposal);
        await Check("SELECT count(*) FROM app.notification WHERE id=@notice AND created_at=@created AND read_at IS NOT NULL",1L);
        await tx.SaveAsync("withdrawal");await Notify(owner,"proposal_withdrawn",proposal);await Notify(owner,"proposal_withdrawn",proposal);
        await Check("SELECT count(*) FROM app.notification WHERE entity_id=@proposal AND type_code='proposal_withdrawn'",1L);await tx.RollbackAsync("withdrawal");
        await Check("SELECT count(*) FROM app.notification WHERE entity_id=@proposal AND type_code='proposal_withdrawn'",0L);
        await Notify(owner,"not_an_approved_type",proposal);
        await Check("SELECT count(*) FROM app.notification WHERE entity_id=@proposal",1L);
        var endpoint=typeof(TaskProposalEndpoints);var taskType=endpoint.GetNestedType("TaskLock",BindingFlags.NonPublic)!;var proposalType=endpoint.GetNestedType("ProposalLock",BindingFlags.NonPublic)!;
        var taskLock=Activator.CreateInstance(taskType,task,owner,"receiving_proposals",DateTimeOffset.UtcNow.AddDays(10),false,5000m)!;
        var proposalLock=Activator.CreateInstance(proposalType,proposal,task,solver,"pending",5000m,owner,false,"offered",5000m,null,null,null)!;
        await Call(endpoint,"FinalizeSelection",c,tx,taskLock,proposalLock,5000m,null,owner,CancellationToken.None);
        await Call(endpoint,"RejectOtherPendingProposals",c,tx,task,proposal,CancellationToken.None);
        q.CommandText="SELECT id FROM app.task_assignment WHERE task_id=@task";var assignment=(Guid)(await q.ExecuteScalarAsync())!;ids.Add(assignment);q.Parameters.AddWithValue("assignment",assignment);
        await Check("SELECT count(*) FROM app.notification WHERE entity_id=@assignment AND type_code='proposal_selected' AND recipient_user_id=@solver AND mode='forge' AND dedupe_key IS NOT NULL",1L);
        await Check("SELECT count(*) FROM app.notification WHERE entity_id=@competitor AND type_code='proposal_rejected' AND recipient_user_id=@other AND mode='forge' AND dedupe_key IS NOT NULL",1L);
        await Notify(other,"proposal_rejected",competitor);
        await Check("SELECT count(*) FROM app.notification WHERE entity_id=@competitor",1L);
        foreach(var item in new[]{("submission_received","work_submitted",owner,"task_submission",submission),("revision_requested","revision_requested",solver,"task_submission",submission),("submission_received","work_resubmitted",owner,"task_submission",Guid.NewGuid()),("task_completed","task_completed",solver,"task_completion",completion)}){
            ids.Add(item.Item5);if(q.Parameters.Contains("source"))q.Parameters.Remove("source");q.Parameters.AddWithValue("source",item.Item5);if(q.Parameters.Contains("type"))q.Parameters.Remove("type");q.Parameters.AddWithValue("type",item.Item1);if(q.Parameters.Contains("recipient"))q.Parameters.Remove("recipient");q.Parameters.AddWithValue("recipient",item.Item3);
            await Call(typeof(TaskExecutionEndpoints),"NotifyExecution",c,tx,item.Item3,item.Item1,item.Item2,item.Item4,item.Item5,task,NullLogger.Instance,CancellationToken.None);
            await Call(typeof(TaskExecutionEndpoints),"NotifyExecution",c,tx,item.Item3,item.Item1,item.Item2,item.Item4,item.Item5,task,NullLogger.Instance,CancellationToken.None);
            await Check("SELECT count(*) FROM app.notification WHERE entity_id=@source AND type_code=@type AND recipient_user_id=@recipient AND mode='forge' AND dedupe_key='forge:'||@type||':'||entity_type||':'||entity_id::text AND deep_link='/dashboard/tasks/work/'||@task::text",1L);
        }
        await Check("SELECT count(*) FROM app.notification WHERE entity_id=@assignment AND recipient_user_id=@owner",0L);
        await tx.RollbackAsync();
        await using var post=c.CreateCommand();post.CommandText="SELECT count(*) FROM app.notification WHERE entity_id=ANY(@ids)";post.Parameters.AddWithValue("ids",ids.ToArray());
        if((long)(await post.ExecuteScalarAsync())! !=0)throw new Exception("Rolled-back notices remained");checks++;
        post.CommandText="SELECT count(*) FROM app.task WHERE id=@task";post.Parameters.Clear();post.Parameters.AddWithValue("task",task);
        if((long)(await post.ExecuteScalarAsync())! !=0)throw new Exception("Rolled-back task remained");checks++;
        Console.WriteLine($"PASS: {checks} notification producer/recipient/mode/key/read-state/idempotency/selection/competitor-rejection/rollback assertions. Production helpers invoked; all fixtures rolled back. This is not authenticated HTTP or browser acceptance.");
    }
}
