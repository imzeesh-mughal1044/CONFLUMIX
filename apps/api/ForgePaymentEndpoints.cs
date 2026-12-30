using System.Security.Claims;
using System.Text.Json;
using Npgsql;

namespace Conflumix.Api;

// Domain eligibility and reconciliation only. Safepay transport/signatures remain shared.
public static class ForgePaymentEndpoints
{
    public static void MapForgePaymentEndpoints(this IEndpointRouteBuilder app)
    {
        var group=app.MapGroup("/api/tasks/{taskId:guid}/payment")
            .RequireAuthorization().RequireRateLimiting("forge");
        group.MapGet("",Read);
        group.MapPost("/{operation}",Change);
    }

    internal sealed record Assignment(Guid Id,Guid Task,Guid Owner,Guid Solver,string Title,
        string PublisherName,string SolverName,decimal? Amount,bool Eligible);

    internal static async Task<Assignment?> Gate(NpgsqlConnection db,NpgsqlTransaction? tx,
        Guid task,Guid? actor,bool locked,CancellationToken ct)
    {
        await using var q=new NpgsqlCommand("""
            SELECT a.id,t.id,a.owner_user_id,a.solver_user_id,t.title,
              coalesce(o.display_name,o.full_name),coalesce(s.display_name,s.full_name),a.agreed_compensation,
              (t.status='completed' AND a.status='completed' AND p.status='completed'
               AND a.currency='PKR' AND a.agreed_compensation>0
               AND a.agreed_compensation*100=trunc(a.agreed_compensation*100)
               AND a.agreed_compensation*100<=9223372036854775807
               AND a.owner_user_id<>a.solver_user_id
               AND EXISTS(SELECT 1 FROM app.task_completion c WHERE c.assignment_id=a.id
                 AND c.task_id=t.id AND c.outcome='completed' AND c.confirmed_by=a.owner_user_id)
               AND EXISTS(SELECT 1 FROM app.task_submission v WHERE v.assignment_id=a.id
                 AND v.task_id=t.id AND v.status='accepted'))
            FROM app.task t JOIN app.task_assignment a ON a.task_id=t.id AND a.owner_user_id=t.owner_user_id
            JOIN app.task_proposal p ON p.id=a.proposal_id AND p.task_id=t.id AND p.solver_user_id=a.solver_user_id
            JOIN app.user_profile o ON o.user_id=a.owner_user_id JOIN app.user_profile s ON s.user_id=a.solver_user_id
            WHERE t.id=@task AND (@actor::uuid IS NULL OR a.owner_user_id=@actor OR a.solver_user_id=@actor)
            """+(locked?" FOR UPDATE OF t,a":""),db,tx);
        q.Parameters.AddWithValue("task",task);
        q.Parameters.Add("actor",NpgsqlTypes.NpgsqlDbType.Uuid).Value=(object?)actor??DBNull.Value;
        await using var r=await q.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct)?new(r.GetGuid(0),r.GetGuid(1),r.GetGuid(2),r.GetGuid(3),
            r.GetString(4),r.GetString(5),r.GetString(6),r.IsDBNull(7)?null:r.GetDecimal(7),
            !r.IsDBNull(8)&&r.GetBoolean(8)):null;
    }

    private static async Task<IResult> Read(Guid taskId,ClaimsPrincipal user,ProfileStore profiles,
        ConflumixDatabase database,SafepaySandboxClient provider,CancellationToken ct)
    {
        var actor=await profiles.EnsureAsync(user,ct);
        if(actor is not {Status:"active"})return Results.Unauthorized();
        if(database.DataSource is null)return Unavailable();
        await using var db=await database.DataSource.OpenObservedConnectionAsync(ct);
        var a=await Gate(db,null,taskId,actor.AccountId,false,ct);
        return a is null?Results.NotFound():await Snapshot(db,a,actor.AccountId,provider.IsConfigured,ct);
    }

    private static async Task<IResult> Snapshot(NpgsqlConnection db,Assignment a,Guid actor,bool configured,CancellationToken ct)
    {
        await using var q=new NpgsqlCommand("""
            SELECT jsonb_build_object('id',p.id,'state',p.state,'amountMinor',p.amount_minor,
              'createdAt',p.created_at,'updatedAt',p.updated_at,
              'attempts',coalesce((SELECT jsonb_agg(v.value ORDER BY v.started_at DESC,v.id DESC) FROM
                (SELECT x.id,x.started_at,jsonb_build_object('id',x.id,'state',x.state,
                  'tracker',x.tracker_token,'startedAt',x.started_at,'verifiedAt',x.verified_at,
                  'failureCode',x.failure_code) value FROM app.payment_attempt x
                 WHERE x.payment_id=p.id ORDER BY x.started_at DESC,x.id DESC LIMIT 50) v),'[]'))::text
            FROM app.payment p WHERE p.mode='forge' AND p.subject_type='task_assignment' AND p.subject_id=@id
            """,db);
        q.Parameters.AddWithValue("id",a.Id);
        var raw=await q.ExecuteScalarAsync(ct);
        JsonElement? payment=raw is string json?JsonSerializer.Deserialize<JsonElement>(json):null;
        var state=payment?.GetProperty("state").GetString()??"not_started";
        return Results.Ok(new {taskId=a.Task,assignmentId=a.Id,taskTitle=a.Title,publisherName=a.PublisherName,
            solverName=a.SolverName,agreedCompensation=a.Amount,currency="PKR",method="safepay_sandbox",
            eligible=a.Eligible,canPay=configured&&actor==a.Owner&&a.Eligible&&
                state is "not_started" or "sandbox_cancelled" or "sandbox_expired" or "sandbox_failed",
            canResume=configured&&actor==a.Owner&&a.Eligible&&state=="pending_sandbox",
            canVerify=configured&&payment.HasValue&&state!="sandbox_confirmed",
            providerConfigured=configured,payment});
    }

    private static async Task<IResult> Change(Guid taskId,string operation,HttpRequest request,
        ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase database,
        SafepaySandboxClient provider,CancellationToken ct)
    {
        if(operation is not ("checkout" or "verify"))return Results.NotFound();
        // This API accepts no client amount, recipient, assignment or redirect override.
        if(request.ContentLength is >0 || request.Headers.ContainsKey("Transfer-Encoding") || request.Query.Count>0)
            return Results.BadRequest(new{error="This action accepts no payment parameters or request body."});
        var actor=await profiles.EnsureAsync(user,ct);
        if(actor is not {Status:"active"})return Results.Unauthorized();
        if(database.DataSource is null||!provider.IsConfigured)return Unavailable();
        await using var db=await database.DataSource.OpenObservedConnectionAsync(ct);
        var a=await Gate(db,null,taskId,actor.AccountId,false,ct);
        if(a is null)return Results.NotFound();
        if(operation=="checkout"&&actor.AccountId!=a.Owner)return Results.Forbid();
        try
        {
            if(operation=="verify")
            {
                await Reconcile(db,provider,taskId,null,null,ct);
                return await Snapshot(db,a,actor.AccountId,true,ct);
            }
            Guid paymentId=Guid.Empty,attemptId=Guid.Empty;string? tracker=null;bool create=false;
            await using(var tx=await db.BeginTransactionAsync(ct))
            {
                a=await Gate(db,tx,taskId,actor.AccountId,true,ct);
                if(a is null)return Results.NotFound();
                if(!a.Eligible)return Conflict("Payment becomes available after the publisher accepts the submitted work.");
                string? state=null;
                await using(var existing=new NpgsqlCommand("SELECT id,state FROM app.payment WHERE mode='forge' AND subject_type='task_assignment' AND subject_id=@id FOR UPDATE",db,tx))
                {
                    existing.Parameters.AddWithValue("id",a.Id);await using var r=await existing.ExecuteReaderAsync(ct);
                    if(await r.ReadAsync(ct)){paymentId=r.GetGuid(0);state=r.GetString(1);}
                }
                if(state=="sandbox_confirmed")return Conflict("This assignment already has a verified Sandbox payment.");
                if(state=="reconciliation_required")return Conflict("The previous payment needs reconciliation before another checkout can be opened.");
                if(state=="pending_sandbox")
                {
                    await using var existing=new NpgsqlCommand("SELECT id,tracker_token,state FROM app.payment_attempt WHERE payment_id=@id ORDER BY started_at DESC,id DESC LIMIT 1",db,tx);
                    existing.Parameters.AddWithValue("id",paymentId);await using var r=await existing.ExecuteReaderAsync(ct);
                    if(!await r.ReadAsync(ct)||r.IsDBNull(1)||r.GetString(2)!="pending")
                        return Conflict("Checkout is being prepared or requires reconciliation. Refresh the payment status.");
                    attemptId=r.GetGuid(0);tracker=r.GetString(1);
                }
                else
                {
                    if(state is not (null or "sandbox_failed" or "sandbox_cancelled" or "sandbox_expired"))
                        return Conflict("This payment cannot start another attempt.");
                    var amount=checked((long)(a.Amount!.Value*100));
                    if(state is null)
                    {
                        paymentId=Guid.NewGuid();
                        await using var insert=new NpgsqlCommand("""
                            INSERT INTO app.payment(id,mode,subject_type,subject_id,forge_assignment_id,payer_user_id,method,state,amount_minor,currency)
                            VALUES(@id,'forge','task_assignment',@assignment,@assignment,@owner,'safepay_sandbox','pending_sandbox',@amount,'PKR')
                            """,db,tx);
                        insert.Parameters.AddWithValue("id",paymentId);insert.Parameters.AddWithValue("assignment",a.Id);
                        insert.Parameters.AddWithValue("owner",a.Owner);insert.Parameters.AddWithValue("amount",amount);
                        await insert.ExecuteNonQueryAsync(ct);
                    }
                    else
                    {
                        await using var reset=new NpgsqlCommand("UPDATE app.payment SET state='pending_sandbox',updated_at=now() WHERE id=@id",db,tx);
                        reset.Parameters.AddWithValue("id",paymentId);await reset.ExecuteNonQueryAsync(ct);
                    }
                    attemptId=Guid.NewGuid();create=true;
                    await using var attempt=new NpgsqlCommand("""
                        INSERT INTO app.payment_attempt(id,payment_id,forge_assignment_id,provider,environment,state,amount_minor,currency)
                        VALUES(@id,@payment,@assignment,'safepay','sandbox','initializing',@amount,'PKR')
                        """,db,tx);
                    attempt.Parameters.AddWithValue("id",attemptId);attempt.Parameters.AddWithValue("payment",paymentId);
                    attempt.Parameters.AddWithValue("assignment",a.Id);attempt.Parameters.AddWithValue("amount",amount);
                    await attempt.ExecuteNonQueryAsync(ct);
                }
                await tx.CommitAsync(ct);
            }
            // Never hold database locks over provider HTTP. A committed initializing attempt blocks duplicates.
            if(create)
            {
                try
                {
                    tracker=await provider.StartAsync(a.Id,checked((long)(a.Amount!.Value*100)),"forge",ct);
                    await using var save=new NpgsqlCommand("UPDATE app.payment_attempt SET tracker_token=@tracker,state='pending' WHERE id=@id AND state='initializing'",db);
                    save.Parameters.AddWithValue("tracker",tracker);save.Parameters.AddWithValue("id",attemptId);
                    await save.ExecuteNonQueryAsync(ct);
                }
                catch(Exception e) when(e is HttpRequestException or InvalidOperationException or JsonException or OperationCanceledException)
                {
                    // Provider may have created a tracker despite a lost response: never allow a blind retry.
                    using var recovery=new CancellationTokenSource(TimeSpan.FromSeconds(10));
                    await using var uncertain=new NpgsqlCommand("""
                        UPDATE app.payment_attempt SET state='reconciliation_required',failure_code='setup_uncertain' WHERE id=@id;
                        UPDATE app.payment SET state='reconciliation_required',updated_at=now() WHERE id=@payment;
                        """,db);
                    uncertain.Parameters.AddWithValue("id",attemptId);uncertain.Parameters.AddWithValue("payment",paymentId);
                    await uncertain.ExecuteNonQueryAsync(recovery.Token);
                    return Unavailable();
                }
            }
            else
            {
                await Reconcile(db,provider,taskId,null,tracker,ct);
                await using var check=new NpgsqlCommand("SELECT state FROM app.payment_attempt WHERE id=@id",db);
                check.Parameters.AddWithValue("id",attemptId);
                if((string?)await check.ExecuteScalarAsync(ct)!="pending")return Conflict("Payment status changed. Refresh before opening checkout.");
            }
            var checkoutUrl=await provider.ResumeAsync(taskId,tracker!,"forge",ct);
            return Results.Ok(new{checkoutUrl,assignmentId=a.Id,attemptId});
        }
        catch(Exception e) when(e is HttpRequestException or JsonException or InvalidOperationException or TaskCanceledException)
        {return Unavailable();}
    }

    internal static async Task<bool> TryProcessWebhook(NpgsqlConnection db,SafepaySandboxClient provider,
        string tracker,Guid eventId,CancellationToken ct)
    {
        await using var q=new NpgsqlCommand("""
            SELECT a.task_id FROM app.payment_attempt x JOIN app.payment p
              ON p.id=x.payment_id AND p.mode='forge' AND p.subject_type='task_assignment'
              AND p.subject_id=x.forge_assignment_id
            JOIN app.task_assignment a ON a.id=x.forge_assignment_id WHERE x.tracker_token=@tracker
            """,db);
        q.Parameters.AddWithValue("tracker",tracker);
        if(await q.ExecuteScalarAsync(ct) is not Guid task)return false;
        await Reconcile(db,provider,task,eventId,tracker,ct);return true;
    }

    internal static async Task Reconcile(NpgsqlConnection db,SafepaySandboxClient provider,Guid task,
        Guid? eventId,string? eventTracker,CancellationToken ct)
    {
        Guid attempt,payment;string tracker;long amount;
        await using(var q=new NpgsqlCommand("""
            SELECT x.id,p.id,x.tracker_token,x.amount_minor FROM app.payment_attempt x
            JOIN app.payment p ON p.id=x.payment_id AND p.mode='forge' AND p.subject_id=x.forge_assignment_id
            JOIN app.task_assignment a ON a.id=x.forge_assignment_id
            WHERE a.task_id=@task AND x.tracker_token IS NOT NULL AND (@tracker::text IS NULL OR x.tracker_token=@tracker)
            ORDER BY x.started_at DESC,x.id DESC LIMIT 1
            """,db))
        {
            q.Parameters.AddWithValue("task",task);q.Parameters.Add("tracker",NpgsqlTypes.NpgsqlDbType.Text).Value=(object?)eventTracker??DBNull.Value;
            await using var r=await q.ExecuteReaderAsync(ct);if(!await r.ReadAsync(ct))return;
            attempt=r.GetGuid(0);payment=r.GetGuid(1);tracker=r.GetString(2);amount=r.GetInt64(3);
        }
        var verified=await provider.FetchAsync(tracker,ct);
        await using var tx=await db.BeginTransactionAsync(ct);
        var a=await Gate(db,tx,task,null,true,ct);if(a is null)return;
        string current;bool latest;
        await using(var q=new NpgsqlCommand("""
            SELECT p.state,(SELECT id FROM app.payment_attempt WHERE payment_id=p.id ORDER BY started_at DESC,id DESC LIMIT 1)=@attempt
            FROM app.payment p WHERE p.id=@payment FOR UPDATE
            """,db,tx))
        {q.Parameters.AddWithValue("attempt",attempt);q.Parameters.AddWithValue("payment",payment);
            await using var r=await q.ExecuteReaderAsync(ct);await r.ReadAsync(ct);current=r.GetString(0);latest=r.GetBoolean(1);}
        var mismatch=verified.Tracker!=tracker||verified.AmountMinor!=amount||verified.Currency!="PKR"||
            !a.Eligible||a.Amount*100!=amount||(!latest&&verified.State=="TRACKER_ENDED");
        string? attemptState=null,paymentState=null;
        if(current!="sandbox_confirmed")
        {
            if(mismatch){attemptState="reconciliation_required";paymentState="reconciliation_required";}
            else if(latest)
                (attemptState,paymentState)=verified.State switch {
                    "TRACKER_ENDED"=>("confirmed","sandbox_confirmed"),
                    "TRACKER_CANCELLED"=>("cancelled","sandbox_cancelled"),
                    "TRACKER_EXPIRED"=>("expired","sandbox_expired"),
                    // Card-attempt failure is not proof that its tracker cannot still settle.
                    "TRACKER_REVERSED" or "TRACKER_VOIDED"=>("failed","sandbox_failed"),
                    _=>(null,null)};
            if(attemptState is not null)
            {
                await using var update=new NpgsqlCommand("""
                    UPDATE app.payment_attempt SET state=@state,verified_at=now(),failure_code=@failure WHERE id=@attempt AND @latest;
                    UPDATE app.payment SET state=@paymentState,updated_at=now() WHERE id=@payment;
                    """,db,tx);
                update.Parameters.AddWithValue("state",attemptState);update.Parameters.AddWithValue("paymentState",paymentState!);
                update.Parameters.Add("failure",NpgsqlTypes.NpgsqlDbType.Text).Value=mismatch?"provider_mismatch":DBNull.Value;
                update.Parameters.AddWithValue("attempt",attempt);update.Parameters.AddWithValue("payment",payment);
                update.Parameters.AddWithValue("latest",latest);
                await update.ExecuteNonQueryAsync(ct);
                if(current!=paymentState && paymentState=="sandbox_confirmed")
                    foreach(var recipient in new[]{a.Owner,a.Solver})
                        await Notify(db,tx,a,recipient,"forge_payment_verified","FORGE Sandbox payment verified",
                            "The provider verified the agreed task payment in Sandbox. This is not a solver payout.",$"{payment}:verified",ct);
                else if(current!=paymentState&&attemptState is "failed" or "cancelled" or "expired")
                    await Notify(db,tx,a,a.Owner,"forge_payment_failed","FORGE payment session ended",
                        "The provider confirmed this session ended without payment. A new checkout is available.",$"{attempt}:ended",ct);
            }
        }
        if(eventId.HasValue)
        {
            await using var done=new NpgsqlCommand("""
                UPDATE app.payment_provider_event SET attempt_id=@attempt,processing_state=@state,processed_at=now()
                WHERE id=@id AND processing_state='received'
                """,db,tx);
            done.Parameters.AddWithValue("attempt",attempt);done.Parameters.AddWithValue("id",eventId.Value);
            done.Parameters.AddWithValue("state",mismatch?"reconciliation_required":"processed");await done.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);
    }

    private static Task Notify(NpgsqlConnection db,NpgsqlTransaction tx,Assignment a,Guid recipient,
        string type,string title,string body,string key,CancellationToken ct)=>NotificationEndpoints.Add(db,tx,
        recipient,"forge",type,title,body,"task_assignment",a.Id,$"/dashboard/tasks/work/{a.Task}#payment",$"forge-payment:{key}",ct);

    internal static Task Required(NpgsqlConnection db,NpgsqlTransaction tx,Guid task,Guid assignment,Guid owner,CancellationToken ct)
        =>NotificationEndpoints.Add(db,tx,owner,"forge","forge_payment_required","FORGE payment available",
            "You accepted the deliverable. Review the agreed compensation and pay through Safepay Sandbox.",
            "task_assignment",assignment,$"/dashboard/tasks/work/{task}#payment",$"forge-payment:{assignment}:required",ct);

    private static IResult Conflict(string error)=>Results.Conflict(new{error});
    private static IResult Unavailable()=>Results.Problem(statusCode:503,title:"Payment temporarily unavailable",
        detail:"The payment service could not complete this action. Refresh status before trying again; uncertain attempts require reconciliation.");
}
