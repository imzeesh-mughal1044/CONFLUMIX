using System.Data;
using System.Security.Claims;
using System.Text.Json;
using Npgsql;
using NpgsqlTypes;

namespace Conflumix.Api;

/// <summary>The assignment is the persistent workroom identity; GET never creates records.</summary>
public static partial class TaskExecutionEndpoints
{
    public static void MapTaskExecutionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/tasks/{taskId:guid}/workroom").RequireAuthorization().RequireRateLimiting("forge");
        group.MapGet("", Read);
        group.MapGet("/activity", EarlierActivity);
        group.MapPost("/{operation}", Change);
        MapAttachments(group);
        app.MapGet("/api/tasks/feedback", ReadAccountFeedback).RequireAuthorization().RequireRateLimiting("forge");
    }

    private static async Task<IResult> ReadAccountFeedback(string? tab,int? page,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        tab??="received";var currentPage=page??1;
        if(tab is not ("received" or "submitted" or "pending") || currentPage is <1 or >10000)return Invalid("Choose a valid feedback section and page.");
        var profile=await profiles.EnsureAsync(user,ct);if(profile is null)return Results.Unauthorized();
        if(profile.Status is "suspended" or "deleted")return Results.Forbid();if(db.DataSource is null)return Unavailable();
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);
        await using var tx=await c.BeginTransactionAsync(IsolationLevel.RepeatableRead,ct);
        await using var q=c.CreateCommand();q.Transaction=tx;q.Parameters.AddWithValue("actor",profile.AccountId);
        q.CommandText=TaskFeedbackSql.AccountSummary;
        var counts=JsonSerializer.Deserialize<JsonElement>((string)(await q.ExecuteScalarAsync(ct))!);
        q.CommandText=TaskFeedbackSql.AccountItems(tab);q.Parameters.AddWithValue("offset",(currentPage-1)*20);
        var items=new List<JsonElement>();
        await using(var r=await q.ExecuteReaderAsync(ct))while(await r.ReadAsync(ct))items.Add(JsonSerializer.Deserialize<JsonElement>(r.GetString(0)));
        await tx.CommitAsync(ct);
        return Results.Ok(new {items,counts,page=currentPage,pageSize=20,total=counts.GetProperty(tab).GetInt64()});
    }

    private const string GateSql = """
        SELECT t.owner_user_id,a.solver_user_id,t.status,a.status,t.version,a.id,a.proposal_id
        FROM app.task t JOIN app.task_assignment a ON a.task_id=t.id
        JOIN app.task_proposal p ON p.id=a.proposal_id AND p.task_id=t.id AND p.solver_user_id=a.solver_user_id
        WHERE t.id=@task AND a.owner_user_id=t.owner_user_id AND p.status IN ('accepted','completed')
          AND (t.owner_user_id=@actor OR a.solver_user_id=@actor)
        """;

    private static async Task<ExecutionGate?> Gate(NpgsqlConnection c,NpgsqlTransaction tx,Guid task,Guid actor,bool locked,CancellationToken ct)
    {
        await using var q=c.CreateCommand();q.Transaction=tx;q.CommandText=GateSql+(locked?" FOR UPDATE OF t,a;":";");
        q.Parameters.AddWithValue("task",task);q.Parameters.AddWithValue("actor",actor);
        await using var r=await q.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct)?new(r.GetGuid(0),r.GetGuid(1),r.GetString(2),r.GetString(3),r.GetInt32(4),r.GetGuid(5),r.GetGuid(6)):null;
    }

    private static async Task<IResult> Read(Guid taskId,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var profile=await profiles.EnsureAsync(user,ct);if(profile is null)return Results.Unauthorized();
        if(profile.Status is "suspended" or "deleted")return Results.Forbid();
        if(db.DataSource is null)return Unavailable();
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);
        await using var tx=await c.BeginTransactionAsync(IsolationLevel.RepeatableRead,ct);
        var gate=await Gate(c,tx,taskId,profile.AccountId,false,ct);if(gate is null)return Results.NotFound();
        if(!await ExecutionSchemaReady(c,tx,ct))return SchemaPending();
        await using var q=c.CreateCommand();q.Transaction=tx;q.Parameters.AddWithValue("task",taskId);
        q.CommandText="""
            SELECT jsonb_build_object(
                'id',t.id,'slug',t.slug,'title',t.title,'description',t.description,
                'expectedDeliverable',COALESCE(t.expected_deliverable,t.expected_outcome),
                'requirements',t.requirements,'submissionExpectation',t.submission_expectation,
                'budget',t.budget_amount,'budgetType',t.budget_type,'currency',t.currency,
                'deadline',t.deadline,'publishedAt',t.published_at,'createdAt',t.created_at,'updatedAt',t.updated_at,'status',t.status,'version',t.version,
                'category',c.name,'arrangement',t.arrangement,'locality',l.name,
                'skills',COALESCE((SELECT jsonb_agg(s.name ORDER BY s.name) FROM app.task_required_skill s WHERE s.task_id=t.id),'[]'),
                'ownerName',COALESCE(owner.display_name,'Task owner'),
                'solverName',COALESCE(solver.display_name,'Selected solver'),
                'proposal',jsonb_build_object('id',p.id,'approach',p.approach,'experience',p.experience,
                    'completionDate',p.completion_date,'proposedCompensation',p.proposed_compensation,
                    'submittedAt',p.submitted_at,'createdAt',p.created_at,'updatedAt',p.updated_at,'status',p.status),
                'assignment',jsonb_build_object('id',a.id,'status',a.status,'assignedAt',a.assigned_at,
                    'agreedCompensation',a.agreed_compensation))::text
            FROM app.task t JOIN app.task_assignment a ON a.task_id=t.id
            JOIN app.task_proposal p ON p.id=a.proposal_id
            LEFT JOIN app.user_profile owner ON owner.user_id=t.owner_user_id
            LEFT JOIN app.user_profile solver ON solver.user_id=a.solver_user_id
            LEFT JOIN ref.category c ON c.id=t.category_id LEFT JOIN ref.locality l ON l.id=t.locality_id
            WHERE t.id=@task;
            """;
        var task=JsonSerializer.Deserialize<JsonElement>((string)(await q.ExecuteScalarAsync(ct))!);
        var submissions=await JsonRows(c,tx,"""
            SELECT jsonb_build_object('id',s.id,'taskId',s.task_id,'version',s.version,'message',s.message,
                'deliverableDescription',s.deliverable_description,'completionNotes',s.completion_notes,
                'links',s.links,'status',s.status,'submittedAt',s.submitted_at,'relatedRevisionId',s.revision_id)::text
            FROM app.task_submission s WHERE s.task_id=@task ORDER BY s.version,s.id
            """,taskId,ct);
        var revisions=await JsonRows(c,tx,"""
            SELECT jsonb_build_object('id',r.id,'taskId',r.task_id,'submissionId',r.submission_id,
                'instructions',r.instructions,'requestedAt',r.requested_at,'resolvedAt',r.resolved_at)::text
            FROM app.task_revision r WHERE r.task_id=@task ORDER BY r.requested_at,r.id
            """,taskId,ct);
        var activity=await JsonRows(c,tx,"""
            SELECT jsonb_build_object('id',a.id,'taskId',a.task_id,'type',a.event_type,
                'actorName',COALESCE(p.display_name,'Account unavailable'),'actorUserId',a.actor_user_id,
                'occurredAt',a.occurred_at,'detail',a.detail)::text
            FROM app.task_activity a LEFT JOIN app.user_profile p ON p.user_id=a.actor_user_id
            WHERE a.task_id=@task AND (
                EXISTS(SELECT 1 FROM app.task own WHERE own.id=@task AND own.owner_user_id=@actor)
                OR a.actor_user_id=@actor OR a.actor_user_id=(SELECT owner_user_id FROM app.task WHERE id=@task))
            ORDER BY a.occurred_at DESC,a.id DESC LIMIT 201
            """,taskId,ct,profile.AccountId);
        var reviews=await JsonRows(c,tx,TaskFeedbackSql.Visible,taskId,ct,profile.AccountId);
        await using var feedbackCount=c.CreateCommand();feedbackCount.Transaction=tx;
        feedbackCount.CommandText=TaskFeedbackSql.PendingReceivedCount;
        feedbackCount.Parameters.AddWithValue("task",taskId);feedbackCount.Parameters.AddWithValue("actor",profile.AccountId);
        var receivedPendingFeedbackCount=(long)(await feedbackCount.ExecuteScalarAsync(ct))!;
        await tx.CommitAsync(ct);
        return Results.Ok(new {task,role=profile.AccountId==gate.Owner?"owner":"solver",submissions,revisions,activity=activity.Take(200).Reverse(),activityHasMore=activity.Count>200,reviews,receivedPendingFeedbackCount});
    }

    private static async Task<IResult> EarlierActivity(Guid taskId,DateTimeOffset before,Guid beforeId,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var profile=await profiles.EnsureAsync(user,ct);if(profile is null)return Results.Unauthorized();if(profile.Status is "suspended" or "deleted")return Results.Forbid();if(db.DataSource is null)return Unavailable();
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);await using var tx=await c.BeginTransactionAsync(ct);
        var gate=await Gate(c,tx,taskId,profile.AccountId,false,ct);if(gate is null)return Results.NotFound();
        await using var q=c.CreateCommand();q.Transaction=tx;q.CommandText="""
            SELECT jsonb_build_object('id',a.id,'taskId',a.task_id,'type',a.event_type,
                'actorName',COALESCE(p.display_name,'Account unavailable'),'occurredAt',a.occurred_at,'detail',a.detail)::text
            FROM app.task_activity a LEFT JOIN app.user_profile p ON p.user_id=a.actor_user_id
            WHERE a.task_id=@task AND (a.occurred_at,a.id)<(@before,@beforeId)
              AND (@isOwner OR a.actor_user_id=@actor OR a.actor_user_id=@owner)
            ORDER BY a.occurred_at DESC,a.id DESC LIMIT 201;
            """;
        q.Parameters.AddWithValue("task",taskId);q.Parameters.AddWithValue("before",before.ToUniversalTime());q.Parameters.AddWithValue("beforeId",beforeId);
        q.Parameters.AddWithValue("isOwner",profile.AccountId==gate.Owner);q.Parameters.AddWithValue("actor",profile.AccountId);q.Parameters.AddWithValue("owner",gate.Owner);
        await using var reader=await q.ExecuteReaderAsync(ct);var items=new List<JsonElement>();while(await reader.ReadAsync(ct))items.Add(JsonSerializer.Deserialize<JsonElement>(reader.GetString(0)));
        return Results.Ok(new {items=items.Take(200).Reverse(),hasMore=items.Count>200});
    }

    private static async Task<List<JsonElement>> JsonRows(NpgsqlConnection c,NpgsqlTransaction tx,string sql,Guid task,CancellationToken ct,Guid? actor=null)
    {
        await using var q=c.CreateCommand();q.Transaction=tx;q.CommandText=sql;q.Parameters.AddWithValue("task",task);
        if(actor.HasValue)q.Parameters.AddWithValue("actor",actor.Value);
        await using var reader=await q.ExecuteReaderAsync(ct);var result=new List<JsonElement>();
        while(await reader.ReadAsync(ct))result.Add(JsonSerializer.Deserialize<JsonElement>(reader.GetString(0)));
        return result;
    }

    private static async Task SavePublishedFeedback(NpgsqlConnection c,NpgsqlTransaction tx,Guid task,Guid actor,Guid subject,ExecutionInput input,CancellationToken ct)
    {
        await using var q=c.CreateCommand();q.Transaction=tx;
        q.CommandText="INSERT INTO app.review(author_user_id,subject_user_id,mode,task_id,rating,comment,status) VALUES(@actor,@subject,'forge',@task,@rating,@comment,'published');";
        q.Parameters.AddWithValue("actor",actor);q.Parameters.AddWithValue("subject",subject);q.Parameters.AddWithValue("task",task);
        q.Parameters.Add("rating",NpgsqlTypes.NpgsqlDbType.Smallint).Value=input.Rating.HasValue?(short)input.Rating.Value:DBNull.Value;
        q.Parameters.Add("comment",NpgsqlTypes.NpgsqlDbType.Text).Value=string.IsNullOrWhiteSpace(input.Message)?DBNull.Value:input.Message.Trim();
        await q.ExecuteNonQueryAsync(ct);
    }

    private static async Task<IResult> Change(Guid taskId,string operation,ExecutionInput input,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,ILoggerFactory logs,CancellationToken ct)
    {
        if(operation is not ("start" or "note" or "submit" or "revision" or "complete" or "cancel" or "review"))return Results.NotFound();
        var profile=await profiles.EnsureAsync(user,ct);if(profile is null)return Results.Unauthorized();
        if(profile.Status is "suspended" or "deleted")return Results.Forbid();
        if(db.DataSource is null)return Unavailable();
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);await using var tx=await c.BeginTransactionAsync(ct);
        var logger=logs.CreateLogger("Conflumix.Api.TaskExecution");
        try
        {
            var g=await Gate(c,tx,taskId,profile.AccountId,true,ct);if(g is null)return Results.NotFound();
            if(!await ExecutionSchemaReady(c,tx,ct))return SchemaPending();
            if(input.Version!=g.Version)return Results.Conflict(new {error="The workroom changed. Refresh before trying again."});
            var owner=profile.AccountId==g.Owner;var solver=profile.AccountId==g.Solver;
            var next=g.TaskStatus;var eventType="";Guid? entity=null;Guid? revisionId=null;string? notificationType=null;var notificationEntityType="task_submission";
            var recipient=owner?g.Solver:g.Owner;
            switch(operation)
            {
                case "start":
                    if(!TaskExecutionRules.CanStart(g.TaskStatus,g.AssignmentStatus,solver))return Conflict();
                    next="in_progress";eventType="work_started";break;
                case "note":
                    if(!TaskExecutionRules.CanNote(g.TaskStatus,g.AssignmentStatus))return Conflict();
                    if(input.Message?.Trim().Length is not (>=1 and <=4000))return Invalid("Write a progress note of 1 to 4000 characters.");
                    eventType="progress_note";break;
                case "submit":
                    if(!TaskExecutionRules.CanSubmit(g.TaskStatus,g.AssignmentStatus,solver))return Conflict();
                    if(input.Message?.Trim().Length is not (>=20 and <=8000) || input.DeliverableDescription?.Trim().Length is not (>=20 and <=8000) || input.CompletionNotes?.Length>4000 || !TaskExecutionRules.ValidLinks(input.Links) || input.AttachmentIds is {Length:>10} || input.AttachmentIds?.Distinct().Count()!=input.AttachmentIds?.Length)return Invalid("Provide a message and deliverable description of 20 to 8000 characters, at most five valid HTTPS links, up to ten distinct attachments, and completion notes up to 4000 characters.");
                    if(g.TaskStatus=="revision")
                    {
                        await using var resolve=c.CreateCommand();resolve.Transaction=tx;
                        resolve.CommandText="SELECT id FROM app.task_revision WHERE task_id=@task AND resolved_at IS NULL ORDER BY requested_at,id FOR UPDATE;";
                        resolve.Parameters.AddWithValue("task",taskId);
                        await using(var r=await resolve.ExecuteReaderAsync(ct))
                        {
                            if(!await r.ReadAsync(ct))return Results.Conflict(new {error="An active revision request is required before resubmission."});
                            revisionId=r.GetGuid(0);if(await r.ReadAsync(ct))return Results.Conflict(new {error="Conflicting revision records require review before resubmission."});
                        }
                        await Execute(c,tx,"UPDATE app.task_revision SET resolved_at=now() WHERE task_id=@task AND resolved_at IS NULL;",taskId,g,profile.AccountId,ct);
                    }
                    entity=Guid.NewGuid();
                    await using(var q=c.CreateCommand())
                    {
                        q.Transaction=tx;q.CommandText="""
                            INSERT INTO app.task_submission(id,task_id,assignment_id,version,submitted_by,message,deliverable_description,completion_notes,links,revision_id)
                            SELECT @id,@task,@assignment,COALESCE(max(version),0)+1,@actor,@message,@description,@notes,@links,@revision
                            FROM app.task_submission WHERE task_id=@task;
                            """;
                        AddGate(q,taskId,g,profile.AccountId);q.Parameters.AddWithValue("id",entity.Value);
                        q.Parameters.AddWithValue("message",input.Message!.Trim());q.Parameters.AddWithValue("description",input.DeliverableDescription!.Trim());
                        q.Parameters.Add("notes",NpgsqlDbType.Text).Value=(object?)input.CompletionNotes?.Trim()??DBNull.Value;
                        q.Parameters.Add("revision",NpgsqlDbType.Uuid).Value=(object?)revisionId??DBNull.Value;
                        q.Parameters.AddWithValue("links",input.Links!);await q.ExecuteNonQueryAsync(ct);
                    }
                    if(input.AttachmentIds is {Length:>0})
                    {
                        await using var q=c.CreateCommand();q.Transaction=tx;q.CommandText="""
                            UPDATE app.task_attachment a SET submission_id=@submission
                            FROM app.uploaded_asset u
                            WHERE a.asset_id=u.id AND a.task_id=@task AND a.assignment_id=@assignment
                              AND a.id=ANY(@ids) AND a.submission_id IS NULL AND u.owner_user_id=@actor AND u.deleted_at IS NULL;
                            """;
                        AddGate(q,taskId,g,profile.AccountId);q.Parameters.AddWithValue("submission",entity.Value);q.Parameters.AddWithValue("ids",input.AttachmentIds);
                        if(await q.ExecuteNonQueryAsync(ct)!=input.AttachmentIds.Length)return Invalid("One or more attachments are unavailable or already submitted.");
                    }
                    next="submitted";eventType=g.TaskStatus=="revision"?"work_resubmitted":"work_submitted";notificationType="submission_received";break;
                case "revision":
                    if(!TaskExecutionRules.CanReview(g.TaskStatus,g.AssignmentStatus,owner))return Conflict();
                    if(input.Message?.Trim().Length is not (>=10 and <=4000) || input.SubmissionId is null)return Invalid("Choose a submitted deliverable and provide revision instructions of 10 to 4000 characters.");
                    await using(var q=c.CreateCommand())
                    {
                        q.Transaction=tx;q.CommandText="""
                            WITH reviewed AS (
                                UPDATE app.task_submission SET status='revision_requested'
                                WHERE id=@submission AND task_id=@task AND assignment_id=@assignment AND status='submitted'
                                RETURNING id
                            )
                            INSERT INTO app.task_revision(task_id,submission_id,requested_by,instructions)
                            SELECT @task,id,@actor,@instructions FROM reviewed;
                            """;
                        AddGate(q,taskId,g,profile.AccountId);q.Parameters.AddWithValue("submission",input.SubmissionId.Value);q.Parameters.AddWithValue("instructions",input.Message.Trim());
                        if(await q.ExecuteNonQueryAsync(ct)!=1)return Conflict();
                    }
                    entity=input.SubmissionId;next="revision";eventType="revision_requested";notificationType="revision_requested";break;
                case "complete":
                    if(!TaskExecutionRules.CanReview(g.TaskStatus,g.AssignmentStatus,owner) || input.SubmissionId is null)return Conflict();
                    if(!TaskExecutionRules.ValidFeedback(input.Rating,input.Message,true))return Invalid("Choose a rating from 1 to 5. Written feedback is optional (up to 2000 characters).");
                    await SavePublishedFeedback(c,tx,taskId,profile.AccountId,recipient,input,ct);
                    await using(var q=c.CreateCommand())
                    {
                        q.Transaction=tx;q.CommandText="UPDATE app.task_submission SET status='accepted' WHERE id=@submission AND task_id=@task AND assignment_id=@assignment AND status='submitted';";
                        AddGate(q,taskId,g,profile.AccountId);q.Parameters.AddWithValue("submission",input.SubmissionId.Value);
                        if(await q.ExecuteNonQueryAsync(ct)!=1)return Conflict();
                    }
                    await Execute(c,tx,"UPDATE app.task_assignment SET status='completed',ended_at=now() WHERE id=@assignment;",taskId,g,profile.AccountId,ct);
                    await Execute(c,tx,"UPDATE app.task_proposal SET status='completed',updated_at=now(),version=version+1 WHERE id=@proposal AND status='accepted';",taskId,g,profile.AccountId,ct);
                    await using(var completion=c.CreateCommand())
                    {
                        completion.Transaction=tx;completion.CommandText="INSERT INTO app.task_completion(task_id,assignment_id,confirmed_by,outcome) VALUES(@task,@assignment,@actor,'completed') RETURNING id;";
                        AddGate(completion,taskId,g,profile.AccountId);entity=(Guid)(await completion.ExecuteScalarAsync(ct))!;
                    }
                    notificationEntityType="task_completion";next="completed";eventType="task_completed";notificationType="task_completed";break;
                case "cancel":
                    if(!TaskExecutionRules.CanCancel(g.TaskStatus,g.AssignmentStatus,owner))return Conflict();
                    if(input.Message?.Trim().Length is not (>=10 and <=4000))return Invalid("Record a cancellation reason of 10 to 4000 characters.");
                    await Execute(c,tx,"UPDATE app.task_assignment SET status='cancelled',ended_at=now() WHERE id=@assignment;",taskId,g,profile.AccountId,ct);
                    await Execute(c,tx,"INSERT INTO app.task_completion(task_id,assignment_id,confirmed_by,outcome) VALUES(@task,@assignment,@actor,'cancelled');",taskId,g,profile.AccountId,ct);
                    next="cancelled";eventType="task_cancelled";break;
                case "review":
                    if(g.TaskStatus!="completed" || g.AssignmentStatus!="completed")return Conflict();
                    if(!TaskExecutionRules.ValidFeedback(input.Rating,input.Message,owner))return Invalid("Choose a valid rating or write feedback (up to 2000 characters). Publisher rating is required.");
                    await SavePublishedFeedback(c,tx,taskId,profile.AccountId,recipient,input,ct);
                    eventType="feedback_submitted";break;
            }
            await using(var update=c.CreateCommand())
            {
                update.Transaction=tx;update.CommandText="UPDATE app.task SET status=@status,updated_at=now(),version=version+1 WHERE id=@task AND version=@version;";
                update.Parameters.AddWithValue("status",next);update.Parameters.AddWithValue("task",taskId);update.Parameters.AddWithValue("version",g.Version);
                if(await update.ExecuteNonQueryAsync(ct)!=1)return Conflict();
            }
            await using(var activity=c.CreateCommand())
            {
                activity.Transaction=tx;activity.CommandText="INSERT INTO app.task_activity(task_id,event_type,actor_user_id,detail) VALUES(@task,@type,@actor,@detail);";
                activity.Parameters.AddWithValue("task",taskId);activity.Parameters.AddWithValue("type",eventType);activity.Parameters.AddWithValue("actor",profile.AccountId);
                activity.Parameters.Add("detail",NpgsqlDbType.Text).Value=(object?)((operation is "note" or "cancel" or "revision")?input.Message?.Trim():null)??DBNull.Value;
                await activity.ExecuteNonQueryAsync(ct);
            }
            if(notificationType is not null)
                await NotifyExecution(c,tx,recipient,notificationType,eventType,notificationEntityType,entity!.Value,taskId,logger,ct);
            if(operation=="complete")
                await ForgePaymentEndpoints.Required(c,tx,taskId,g.AssignmentId,profile.AccountId,ct);
            await tx.CommitAsync(ct);return Results.Ok(new {id=entity??taskId,status=next,version=g.Version+1});
        }
        catch(PostgresException error) when(error.SqlState=="23505")
        {
            await tx.RollbackAsync(ct);return Results.Conflict(new {error="This action was already recorded. Refresh the workroom."});
        }
        catch(PostgresException error)
        {
            await tx.RollbackAsync(ct);logger.LogError("FORGE execution failed with SQLSTATE {SqlState}.",error.SqlState);return Unavailable();
        }
    }

    private static void AddGate(NpgsqlCommand q,Guid task,ExecutionGate gate,Guid actor)
    {
        q.Parameters.AddWithValue("task",task);q.Parameters.AddWithValue("assignment",gate.AssignmentId);q.Parameters.AddWithValue("proposal",gate.ProposalId);q.Parameters.AddWithValue("actor",actor);
    }
    private static async Task NotifyExecution(NpgsqlConnection c,NpgsqlTransaction tx,Guid recipient,string notificationType,string eventType,string entityType,Guid entityId,Guid taskId,ILogger logger,CancellationToken ct)
    {
                await using var reference=c.CreateCommand();reference.Transaction=tx;
                reference.CommandText="SELECT EXISTS(SELECT 1 FROM ref.notification_type WHERE code=@type);";
                reference.Parameters.AddWithValue("type",notificationType);
                if((bool)(await reference.ExecuteScalarAsync(ct))!)
                    await NotificationEndpoints.Add(c,tx,recipient,"forge",notificationType,
                        eventType switch {"work_submitted"=>"Deliverable submitted","work_resubmitted"=>"Revised deliverable submitted","revision_requested"=>"Revision requested",_=>"Task completed"},
                        eventType switch {"work_submitted"=>"The selected solver submitted work for your review.","work_resubmitted"=>"The selected solver submitted a revised deliverable for your review.","revision_requested"=>"The publisher requested changes to your submitted deliverable.",_=>"The publisher accepted your deliverable and marked the task complete."},
                        entityType,entityId,$"/dashboard/tasks/work/{taskId}",
                        $"forge:{notificationType}:{entityType}:{entityId:D}",ct);
                else logger.LogWarning("FORGE notification skipped: controlled type {Type} is absent.",notificationType);
    }

    private static async Task<int> Execute(NpgsqlConnection c,NpgsqlTransaction tx,string sql,Guid task,ExecutionGate g,Guid actor,CancellationToken ct)
    {
        await using var q=c.CreateCommand();q.Transaction=tx;q.CommandText=sql;AddGate(q,task,g,actor);return await q.ExecuteNonQueryAsync(ct);
    }
    private static IResult Conflict()=>Results.Conflict(new {error="This action is not permitted in the current workroom state. Refresh to see the latest status."});
    private static async Task<bool> ExecutionSchemaReady(NpgsqlConnection c,NpgsqlTransaction tx,CancellationToken ct)
    {
        await using var q=c.CreateCommand();q.Transaction=tx;q.CommandText="SELECT (SELECT count(*) FROM information_schema.columns WHERE table_schema='app' AND ((table_name='task_submission' AND column_name='revision_id') OR (table_name='task_attachment' AND column_name IN ('assignment_id','submission_id'))))=3;";
        return (bool)(await q.ExecuteScalarAsync(ct))!;
    }
    private static IResult SchemaPending()=>Results.Problem(statusCode:503,title:"Workroom temporarily unavailable",detail:"Task execution is being enabled. Your existing assignment and history have been retained. Please contact the platform team if this continues.");
    private static IResult Invalid(string error)=>Results.BadRequest(new {error});
    private static IResult Unavailable()=>Results.Problem(statusCode:503,title:"Workroom unavailable",detail:"The workroom could not be loaded or updated. Please try again.");
    private sealed record ExecutionGate(Guid Owner,Guid Solver,string TaskStatus,string AssignmentStatus,int Version,Guid AssignmentId,Guid ProposalId);
}

public sealed record ExecutionInput(int Version,string? Message,string? DeliverableDescription,string? CompletionNotes,string[]? Links,Guid? SubmissionId,int? Rating)
{
    public Guid[]? AttachmentIds { get; init; }
}
