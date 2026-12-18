#nullable enable
using System.Reflection;
using System.Text.RegularExpressions;
using Conflumix.Api;
using Microsoft.Extensions.Configuration;
using Npgsql;

internal static class ForgeNotificationRecoveryChecks
{
    public static void PriceContract()
    {
        var method=typeof(TaskProposalEndpoints).GetMethod("BuildPriceNotice",BindingFlags.NonPublic|BindingFlags.Static)!;
        var owner=Guid.NewGuid();var solver=Guid.NewGuid();var task=Guid.NewGuid();var confirmation=Guid.NewGuid();int checks=0;
        object Build(string type,Guid id)=>(method.Invoke(null,[type,id,task,solver,owner,3000.55m,"PKR","Fixture task"]))!;
        object? Field(object value,string field)=>value.GetType().GetProperty(field)!.GetValue(value);
        void Check(bool condition){if(!condition)throw new Exception("Price notice contract failed");checks++;}
        foreach(var type in new[]{"task_price_proposed","task_price_confirmed","task_price_declined"}){
            var value=Build(type,confirmation);var repeated=Build(type,confirmation);var next=Build(type,Guid.NewGuid());
            Check((Guid)Field(value,"Recipient")! == (type=="task_price_proposed"?solver:owner));
            Check(((string)Field(value,"Body")!).Contains("PKR 3,000.55",StringComparison.Ordinal));
            Check(((string)Field(value,"Body")!).Contains("Fixture task",StringComparison.Ordinal));
            Check(((string)Field(value,"Link")!).StartsWith('/'));
            Check(Equals(Field(value,"Dedupe"),Field(repeated,"Dedupe")));
            Check(!Equals(Field(value,"Dedupe"),Field(next,"Dedupe")));
            Check((string)Field(value,"Dedupe")! == $"forge:{type}:task_price_confirmation:{confirmation:D}");
            var expected=type switch {"task_price_proposed"=>"/dashboard/tasks/proposals?status=pending_confirmation","task_price_confirmed"=>$"/dashboard/tasks/work/{task}",_=>$"/dashboard/tasks/posted/{task}/proposals"};
            Check((string)Field(value,"Link")! == expected);
        }
        try{Build("proposal_selected",confirmation);throw new Exception("Unsupported price type accepted");}catch(TargetInvocationException e)when(e.InnerException is ArgumentOutOfRangeException){checks++;}
        Console.WriteLine($"PASS: {checks} approved price-event payload/recipient/currency/precision/context/key/next-confirmation/retry assertions. Pure production builder; not database persistence or authentication.");
    }
    private static NpgsqlConnection Connection()=>new(new ConfigurationBuilder().AddUserSecrets("358379f0-303c-4c1f-93b2-43f9d9d8cb9e").AddEnvironmentVariables().Build().GetConnectionString("Conflumix"));
    public static async Task Classification()
    {
        var source=await File.ReadAllTextAsync("apps/api/NotificationEndpoints.cs");
        var cases=Regex.Matches(source,@"CASE WHEN mode IS NULL AND entity_type IN \([^\r\n]+? END").Select(m=>m.Value).ToArray();
        if(cases.Length!=2||cases[0]!=cases[1])throw new Exception("List/filter classification expressions differ");
        await using var c=Connection();await c.OpenAsync();await using var tx=await c.BeginTransactionAsync();await using var q=c.CreateCommand();q.Transaction=tx;
        q.CommandText="SET TRANSACTION READ ONLY";await q.ExecuteNonQueryAsync();
        q.CommandText=$"SELECT count(*),count(*) FILTER(WHERE ({cases[0]})='forge') FROM app.notification WHERE mode IS NULL AND dedupe_key IS NULL AND entity_type IN ('task_proposal','task_assignment','task_submission','task_completion')";
        long total;await using(var r=await q.ExecuteReaderAsync()){await r.ReadAsync();total=r.GetInt64(0);if(r.GetInt64(1)!=total)throw new Exception("Historical classification mismatch");}
        int combinations=0;
        foreach(var mode in new string?[]{null,"trove","reuse","forge","haven","account"})foreach(var entity in new[]{"task","task_proposal","task_assignment","task_submission","task_completion","task_price_confirmation","donation_handover","unknown"}){
            q.Parameters.Clear();q.Parameters.Add("mode",NpgsqlTypes.NpgsqlDbType.Text).Value=(object?)mode??DBNull.Value;q.Parameters.AddWithValue("entity",entity);
            q.CommandText=$"SELECT {cases[0]} FROM (SELECT @mode::text AS mode,@entity::text AS entity_type) fixture";
            var expected=mode??(entity.StartsWith("task",StringComparison.Ordinal)?"forge":"account");
            if((string)(await q.ExecuteScalarAsync())! != expected)throw new Exception("Explicit mode or cross-marketplace classification changed");combinations++;
        }
        await tx.RollbackAsync();Console.WriteLine($"PASS: both production SQL CASE expressions identical; {total} current legacy FORGE rows classify forge (zero means no legacy cohort); {combinations} explicit/null-mode cross-marketplace cases. READ ONLY, no authenticated HTTP claim.");
    }

    public static async Task Prices()
    {
        await using var c=Connection();await c.OpenAsync();await using var tx=await c.BeginTransactionAsync();await using var q=c.CreateCommand();q.Transaction=tx;
        q.CommandText="SELECT count(*) FROM ref.notification_type WHERE code IN ('task_price_proposed','task_price_confirmed','task_price_declined')";
        if((long)(await q.ExecuteScalarAsync())! !=3){await tx.RollbackAsync();Console.WriteLine("BLOCKED: approved price notification reference codes are not deployed; no fixtures written.");Environment.ExitCode=2;return;}
        q.CommandText="SELECT id FROM app.app_user WHERE status='active' ORDER BY id LIMIT 3";var users=new List<Guid>();await using(var r=await q.ExecuteReaderAsync())while(await r.ReadAsync())users.Add(r.GetGuid(0));
        if(users.Count<3)throw new Exception("Existing active fixture participants required");
        var owner=users[0];var solver=users[1];var other=users[2];var task=Guid.NewGuid();var p1=Guid.NewGuid();var p2=Guid.NewGuid();var f1=Guid.NewGuid();var f2=Guid.NewGuid();
        foreach(var pair in new[]{("owner",owner),("solver",solver),("other",other),("task",task),("p1",p1),("p2",p2),("f1",f1),("f2",f2)})q.Parameters.AddWithValue(pair.Item1,pair.Item2);
        q.CommandText="""
            INSERT INTO app.task(id,owner_user_id,title,slug,description,expected_outcome,budget_type,budget_amount,deadline,status,published_at,pricing_contract_version)
            VALUES(@task,@owner,'Rolled-back price notification verification',@task::text,'Transaction-only fixture','Verify price event persistence','fixed',5000,now()+interval '10 days','receiving_proposals',now(),1);
            INSERT INTO app.task_proposal(id,task_id,solver_user_id,approach,proposed_compensation,status,submitted_at,pricing_mode,offered_amount,minimum_amount,preferred_amount,maximum_amount)
            VALUES(@p1,@task,@solver,'Fixture approach',3500.75,'pending_confirmation',now(),'range',5000,2500.25,3500.75,4000.99),(@p2,@task,@other,'Another fixture approach',3500.75,'pending_confirmation',now(),'range',5000,2500.25,3500.75,4000.99);
            INSERT INTO app.forge_price_confirmation(id,proposal_id,amount,proposed_by) VALUES(@f1,@p1,3000.55,@owner),(@f2,@p2,3100.75,@owner);
            """;await q.ExecuteNonQueryAsync();
        int checks=0;async Task Check(string sql,object expected){q.CommandText=sql;if(!Equals(await q.ExecuteScalarAsync(),expected))throw new Exception("Price notification assertion failed");checks++;}
        var endpoint=typeof(TaskProposalEndpoints);var method=endpoint.GetMethod("NotifyPrice",BindingFlags.NonPublic|BindingFlags.Static)!;
        async Task<bool> Notify(Guid id,string type)=>await (Task<bool>)method.Invoke(null,[c,tx,id,type,CancellationToken.None])!;
        if(!await Notify(f1,"task_price_proposed")||!await Notify(f1,"task_price_proposed")||!await Notify(f2,"task_price_proposed"))throw new Exception("Proposed price event rejected");
        await Check("SELECT count(*) FROM app.notification WHERE entity_id IN (@f1,@f2) AND type_code='task_price_proposed' AND mode='forge'",2L);
        await Check("SELECT count(*) FROM app.notification WHERE entity_id=@f1 AND recipient_user_id=@solver AND body LIKE '%PKR 3,000.55%' AND deep_link='/dashboard/tasks/proposals?status=pending_confirmation' AND dedupe_key='forge:task_price_proposed:task_price_confirmation:'||@f1::text",1L);
        await Check("SELECT count(*) FROM app.task_assignment WHERE task_id=@task",0L);
        await Check("SELECT count(*) FROM app.notification WHERE type_code='proposal_selected' AND entity_id IN (@f1,@f2,@p1,@p2)",0L);
        q.CommandText="UPDATE app.notification SET read_at=now() WHERE entity_id=@f1";await q.ExecuteNonQueryAsync();await Notify(f1,"task_price_proposed");
        await Check("SELECT count(*) FROM app.notification WHERE entity_id=@f1 AND read_at IS NOT NULL",1L);
        await tx.SaveAsync("invalid_acceptance");q.CommandText="UPDATE app.forge_price_confirmation SET status='accepted',decided_at=now() WHERE id=@f1; UPDATE app.task_proposal SET status='accepted' WHERE id=@p1";await q.ExecuteNonQueryAsync();
        if(await Notify(f1,"task_price_confirmed"))throw new Exception("Premature assignment confirmation notification generated");checks++;
        await Check("SELECT count(*) FROM app.notification WHERE entity_id=@f1 AND type_code='task_price_confirmed'",0L);await tx.RollbackAsync("invalid_acceptance");
        q.CommandText="UPDATE app.forge_price_confirmation SET status='declined',decided_at=now() WHERE id=@f1; UPDATE app.task_proposal SET status='withdrawn',withdrawn_at=now() WHERE id=@p1";await q.ExecuteNonQueryAsync();
        if(!await Notify(f1,"task_price_declined")||!await Notify(f1,"task_price_declined"))throw new Exception("Decline event rejected");
        await Check("SELECT count(*) FROM app.notification WHERE entity_id=@f1 AND type_code='task_price_declined' AND recipient_user_id=@owner AND mode='forge' AND deep_link='/dashboard/tasks/posted/'||@task::text||'/proposals'",1L);
        q.CommandText="UPDATE app.forge_price_confirmation SET status='accepted',decided_at=now() WHERE id=@f2";await q.ExecuteNonQueryAsync();
        var taskLock=Activator.CreateInstance(endpoint.GetNestedType("TaskLock",BindingFlags.NonPublic)!,task,owner,"receiving_proposals",DateTimeOffset.UtcNow.AddDays(10),false,5000m)!;
        var proposalLock=Activator.CreateInstance(endpoint.GetNestedType("ProposalLock",BindingFlags.NonPublic)!,p2,task,other,"pending_confirmation",3500.75m,owner,false,"range",5000m,2500.25m,3500.75m,4000.99m)!;
        await (Task)endpoint.GetMethod("FinalizeSelection",BindingFlags.NonPublic|BindingFlags.Static)!.Invoke(null,[c,tx,taskLock,proposalLock,3100.75m,f2,other,CancellationToken.None])!;
        if(!await Notify(f2,"task_price_confirmed")||!await Notify(f2,"task_price_confirmed"))throw new Exception("Accepted-price event rejected");
        await Check("SELECT count(*) FROM app.notification WHERE entity_id=@f2 AND type_code='task_price_confirmed' AND recipient_user_id=@owner AND mode='forge' AND body LIKE '%PKR 3,100.75%' AND deep_link='/dashboard/tasks/work/'||@task::text",1L);
        await Check("SELECT count(*) FROM app.notification n JOIN app.task_assignment a ON a.id=n.entity_id WHERE a.task_id=@task AND n.type_code='proposal_selected' AND n.recipient_user_id=@other",1L);
        await Check("SELECT count(*) FROM app.notification WHERE entity_id=@f2 AND type_code='task_price_confirmed' AND recipient_user_id=@other",0L);
        await tx.RollbackAsync();await using var post=c.CreateCommand();post.CommandText="SELECT count(*) FROM app.notification WHERE entity_id=ANY(@ids)";post.Parameters.AddWithValue("ids",new[]{f1,f2});if((long)(await post.ExecuteScalarAsync())! !=0)throw new Exception("Rolled-back price notices remained");checks++;
        Console.WriteLine($"PASS: {checks} negotiated-price notification persistence/recipient/currency/precision/link/key/retry/read-state/no-premature-assignment/rollback checks. Production helpers invoked; no fixture committed. Not authenticated HTTP acceptance.");
    }
}
