using System.Security.Claims;
using Npgsql;

namespace Conflumix.Api;

/// <summary>Persistent FORGE proposal and manual-selection endpoints. The database remains the authority for duplicate and assignment protection.</summary>
public static partial class TaskProposalEndpoints
{
    public static void MapTaskProposalEndpoints(this IEndpointRouteBuilder app)
    {
        var proposals = app.MapGroup("/api/tasks").RequireAuthorization();
        proposals.MapPost("/{taskId:guid}/proposals", Submit);
        proposals.MapPost("/{taskId:guid}/proposals/{proposalId:guid}/confirm-price", ConfirmPrice);
        proposals.MapGet("/proposals", Mine);
        proposals.MapPatch("/proposals/{proposalId:guid}/withdraw", Withdraw);
        proposals.MapGet("/{taskId:guid}/proposals", ForOwner);
        proposals.MapPost("/{taskId:guid}/proposals/{proposalId:guid}/reject", Reject);
        proposals.MapPost("/{taskId:guid}/proposals/{proposalId:guid}/select", Select);
    }

    private static async Task<IResult> Submit(Guid taskId, ProposalWriteInput input, ClaimsPrincipal user, ProfileStore profiles, ConflumixDatabase db, CancellationToken ct)
    {
        var profile = await ActiveProfile(profiles, user, ct); if (profile is null) return Results.Unauthorized();
        if (db.DataSource is null) return Unavailable();
        var errors = Validate(input); if (errors is not null) return Results.ValidationProblem(errors);
        await using var connection = await db.DataSource.OpenObservedConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        try
        {
            var task = await LockedTask(connection, transaction, taskId, ct);
            if (task is null) return Results.NotFound();
            if (task.OwnerId == profile.AccountId) return Results.Conflict(new { error = "You cannot submit a proposal to your own task." });
            if (!TaskProposalRules.CanSubmit(task.Status, task.Deadline, task.HasAssignment)) return Results.Conflict(new { error = "This task is not accepting proposals." });
            if (input.CompletionDate > DateOnly.FromDateTime(task.Deadline!.Value.UtcDateTime)) return Results.ValidationProblem(new Dictionary<string,string[]> { ["completionDate"] = ["Completion date must not be after the task deadline."] });

            if (!await ForgeProfileEndpoints.Complete(connection, transaction, profile.AccountId, "solver", ct)) return ForgeProfileEndpoints.Required("solver");
            if (!ValidPricing(input, task)) return Results.BadRequest(new { error = "Choose an offered price agreement or a valid positive minimum/preferred/maximum range with at most two decimal places." });
            var proposalId = Guid.NewGuid();
            await using var insert = connection.CreateCommand(); insert.Transaction = transaction;
            insert.CommandText = """
                INSERT INTO app.task_proposal (id,task_id,solver_user_id,approach,experience,completion_date,proposed_compensation,currency,status,submitted_at,pricing_mode,offered_amount,minimum_amount,preferred_amount,maximum_amount)
                VALUES (@id,@task,@solver,@approach,@experience,@completion,@compensation,'PKR','pending',now(),@mode,@offered,@minimum,@preferred,@maximum);
                """;
            insert.Parameters.AddWithValue("id", proposalId); insert.Parameters.AddWithValue("task", taskId); insert.Parameters.AddWithValue("solver", profile.AccountId);
            insert.Parameters.AddWithValue("approach", input.Approach!.Trim()); insert.Parameters.AddWithValue("experience", (object?)input.Experience?.Trim() ?? DBNull.Value);
            insert.Parameters.AddWithValue("completion", input.CompletionDate!.Value); insert.Parameters.AddWithValue("compensation", input.PricingMode == "offered" ? task.Budget!.Value : input.PreferredAmount!.Value);
            insert.Parameters.AddWithValue("mode", input.PricingMode!);insert.Parameters.AddWithValue("offered",task.Budget!.Value);
            AddMoney(insert,"minimum",input.MinimumAmount);AddMoney(insert,"preferred",input.PreferredAmount);AddMoney(insert,"maximum",input.MaximumAmount);
            await insert.ExecuteNonQueryAsync(ct);
            if (task.Status == "published") await UpdateTaskStatus(connection, transaction, taskId, "receiving_proposals", ct);
            await Activity(connection, transaction, taskId, profile.AccountId, "proposal_submitted", ct);
            await Notify(connection, transaction, task.OwnerId, "proposal_received", "New proposal received", "A solver submitted a proposal for your task.", "task_proposal", proposalId, $"/dashboard/tasks/posted/{taskId}/proposals", ct);
            await transaction.CommitAsync(ct);
            return Results.Created($"/api/tasks/proposals/{proposalId}", await ReadById(connection, proposalId, profile.AccountId, false, ct));
        }
        catch (PostgresException error) when (error.SqlState == "23505") { await transaction.RollbackAsync(ct); return Results.Conflict(new { error = "You already have an open proposal for this task." }); }
        catch (PostgresException) { await transaction.RollbackAsync(ct); return Unavailable(); }
    }

    private static async Task<IResult> Mine(string? status, int? page, int? pageSize, ClaimsPrincipal user, ProfileStore profiles, ConflumixDatabase db, CancellationToken ct)
    {
        var profile = await ActiveProfile(profiles, user, ct); if (profile is null) return Results.Unauthorized(); if (db.DataSource is null) return Unavailable();
        if (!TaskProposalRules.IsFilter(status)) return Results.BadRequest(new { error = "Unsupported proposal status filter." });
        var take = Math.Clamp(pageSize ?? 20, 1, 50); var skip = (Math.Max(page ?? 1, 1) - 1) * take;
        await using var connection = await db.DataSource.OpenObservedConnectionAsync(ct);
        var total = await Count(connection, "p.solver_user_id=@user" + (status is null or "all" ? "" : " AND p.status=@status"), profile.AccountId, status, ct);
        var rows = await ReadList(connection, "p.solver_user_id=@user" + (status is null or "all" ? "" : " AND p.status=@status"), profile.AccountId, status, take, skip, false, ct);
        return Results.Ok(new ProposalPage(rows, total, Math.Max(page ?? 1, 1), take, await ReadSummary(connection,"p.solver_user_id=@user",profile.AccountId,ct)));
    }

    private static async Task<IResult> Withdraw(Guid proposalId, ClaimsPrincipal user, ProfileStore profiles, ConflumixDatabase db, CancellationToken ct)
    {
        var profile = await ActiveProfile(profiles, user, ct); if (profile is null) return Results.Unauthorized(); if (db.DataSource is null) return Unavailable();
        await using var connection = await db.DataSource.OpenObservedConnectionAsync(ct); await using var tx = await connection.BeginTransactionAsync(ct);
        await using var find=connection.CreateCommand();find.Transaction=tx;find.CommandText="SELECT task_id FROM app.task_proposal WHERE id=@id AND solver_user_id=@solver;";find.Parameters.AddWithValue("id",proposalId);find.Parameters.AddWithValue("solver",profile.AccountId);
        if(await find.ExecuteScalarAsync(ct) is not Guid taskId)return Results.NotFound();
        await LockedTask(connection,tx,taskId,ct);
        var proposal = await LockedProposal(connection, tx, proposalId, ct); if (proposal is null || proposal.SolverId != profile.AccountId) return Results.NotFound();
        if (!TaskProposalRules.CanWithdraw(proposal.Status, proposal.HasAssignment)) return Results.Conflict(new { error = "This proposal can no longer be withdrawn." });
        await using var update = connection.CreateCommand(); update.Transaction = tx; update.CommandText = "UPDATE app.task_proposal SET status='withdrawn',withdrawn_at=now(),updated_at=now(),version=version+1 WHERE id=@id AND status IN ('pending','pending_confirmation');"; update.Parameters.AddWithValue("id", proposalId);
        if (await update.ExecuteNonQueryAsync(ct) != 1) return Results.Conflict(new { error = "This proposal changed. Refresh and try again." });
        await CancelOffers(connection,tx,proposal.TaskId,ct,proposalId);
        await Activity(connection, tx, proposal.TaskId, profile.AccountId, "proposal_withdrawn", ct); await Notify(connection, tx, proposal.OwnerId, "proposal_withdrawn", "Proposal withdrawn", "A solver withdrew their proposal from your task.", "task_proposal", proposalId, $"/dashboard/tasks/posted/{proposal.TaskId}/proposals", ct);
        await tx.CommitAsync(ct); return Results.Ok(new { id = proposalId, status = "withdrawn" });
    }

    private static async Task<IResult> ForOwner(Guid taskId, string? status, int? page, int? pageSize, ClaimsPrincipal user, ProfileStore profiles, ConflumixDatabase db, CancellationToken ct)
    {
        var profile = await ActiveProfile(profiles, user, ct); if (profile is null) return Results.Unauthorized(); if (db.DataSource is null) return Unavailable();
        if (!TaskProposalRules.IsFilter(status)) return Results.BadRequest(new { error = "Unsupported proposal status filter." });
        await using var connection = await db.DataSource.OpenObservedConnectionAsync(ct); if (!await IsOwner(connection, taskId, profile.AccountId, ct)) return Results.NotFound();
        var take=Math.Clamp(pageSize??20,1,50);var skip=(Math.Max(page??1,1)-1)*take; var where="p.task_id=@task"+(status is null or "all" ? "" : " AND p.status=@status");
        var total=await Count(connection,where,profile.AccountId,status,ct,taskId);var rows=await ReadList(connection,where,profile.AccountId,status,take,skip,true,ct,taskId);
        return Results.Ok(new ProposalPage(rows,total,Math.Max(page??1,1),take,await ReadSummary(connection,"p.task_id=@task",profile.AccountId,ct,taskId)));
    }

    private static async Task<IResult> Reject(Guid taskId, Guid proposalId, ClaimsPrincipal user, ProfileStore profiles, ConflumixDatabase db, CancellationToken ct) => await Resolve(taskId, proposalId, false, null, user, profiles, db, ct);
    private static async Task<IResult> Select(Guid taskId, Guid proposalId, ProposalSelectionInput? input, ClaimsPrincipal user, ProfileStore profiles, ConflumixDatabase db, CancellationToken ct) => await Resolve(taskId, proposalId, true, input, user, profiles, db, ct);

    private static async Task<IResult> Resolve(Guid taskId, Guid proposalId, bool select, ProposalSelectionInput? input, ClaimsPrincipal user, ProfileStore profiles, ConflumixDatabase db, CancellationToken ct)
    {
        var profile=await ActiveProfile(profiles,user,ct);if(profile is null)return Results.Unauthorized();if(db.DataSource is null)return Unavailable();
        await using var connection=await db.DataSource.OpenObservedConnectionAsync(ct);await using var tx=await connection.BeginTransactionAsync(ct);
        try {
            var task=await LockedTask(connection,tx,taskId,ct);if(task is null || task.OwnerId!=profile.AccountId)return Results.NotFound();
            if (!TaskProposalRules.CanReview(task.Status,task.Deadline,task.HasAssignment)) return Results.Conflict(new {error="This task cannot be reviewed in its current state."});
            var proposal=await LockedProposal(connection,tx,proposalId,ct);if(proposal is null || proposal.TaskId!=taskId)return Results.NotFound();
            if (!TaskProposalRules.CanResolve(proposal.Status) || select && proposal.Status!="pending") return Results.Conflict(new {error="This proposal is no longer pending."});
            if (!select) { await CancelOffers(connection,tx,taskId,ct,proposalId); await SetProposal(connection,tx,proposalId,"rejected",ct);await Activity(connection,tx,taskId,profile.AccountId,"proposal_rejected",ct);await Notify(connection,tx,proposal.SolverId,"proposal_rejected","Proposal not selected","The task publisher did not select your proposal.","task_proposal",proposalId,"/dashboard/tasks/proposals",ct);await tx.CommitAsync(ct);return Results.Ok(new {id=proposalId,status="rejected"}); }
            var amount=input?.FinalPrice ?? (proposal.Mode=="offered" && proposal.Offered==task.Budget ? proposal.Offered : null);
            if (!ForgePricingRules.ValidAmount(amount)) return Results.BadRequest(new {error="Specify the final offered price with at most two decimal places."});
            if(proposal.Mode=="range" && !ForgePricingRules.Eligible(proposal.Minimum!.Value,proposal.Maximum!.Value,amount!.Value)) return Results.BadRequest(new {error="The final price must be within the solver's submitted range."});
            if(!ForgePricingRules.ImmediateAgreement(proposal.Mode,proposal.Offered,task.Budget,amount)) {
                await using var offer=connection.CreateCommand();offer.Transaction=tx;offer.CommandText="INSERT INTO app.forge_price_confirmation(proposal_id,amount,proposed_by) VALUES(@proposal,@amount,@actor) RETURNING id;";
                offer.Parameters.AddWithValue("proposal",proposalId);offer.Parameters.AddWithValue("amount",amount!.Value);offer.Parameters.AddWithValue("actor",profile.AccountId);var confirmationId=(Guid)(await offer.ExecuteScalarAsync(ct))!;
                await SetProposal(connection,tx,proposalId,"pending_confirmation",ct);await Activity(connection,tx,taskId,profile.AccountId,"price_proposed",ct);
                if(!await NotifyPrice(connection,tx,confirmationId,"task_price_proposed",ct))return PriceNotificationsUnavailable();
                await tx.CommitAsync(ct);return Results.Ok(new {id=proposalId,status="pending_confirmation",preferenceScore=proposal.Mode=="range"?ForgePricingRules.Preference(proposal.Minimum!.Value,proposal.Preferred!.Value,proposal.Maximum!.Value,amount.Value):null});
            }
            await FinalizeSelection(connection,tx,task,proposal,amount!.Value,null,profile.AccountId,ct);
            await tx.CommitAsync(ct);return Results.Ok(new {id=proposalId,status="accepted"});
        } catch(PostgresException error) when(error.SqlState=="23505"){await tx.RollbackAsync(ct);return Results.Conflict(new {error="A solver has already been selected for this task."});}catch(PostgresException){await tx.RollbackAsync(ct);return Unavailable();}
    }

    private static async Task RejectOtherPendingProposals(NpgsqlConnection connection,NpgsqlTransaction transaction,Guid taskId,Guid selectedProposalId,CancellationToken ct)
    {
        await using var command=connection.CreateCommand();
        command.Transaction=transaction;
        command.CommandText="""
            WITH rejected AS (
                UPDATE app.task_proposal
                SET status='rejected',updated_at=now(),version=version+1
                WHERE task_id=@task AND id<>@selected AND status IN ('pending','pending_confirmation')
                RETURNING id,solver_user_id
            )
            INSERT INTO app.notification(recipient_user_id,type_code,title,body,entity_type,entity_id,deep_link,mode,dedupe_key)
            SELECT solver_user_id,'proposal_rejected','Proposal not selected',
                   'The task publisher selected another proposal.','task_proposal',id,'/dashboard/tasks/proposals',
                   'forge','forge:proposal_rejected:task_proposal:'||id::text
            FROM rejected
            WHERE EXISTS(SELECT 1 FROM ref.notification_type WHERE code='proposal_rejected')
            ON CONFLICT (recipient_user_id,dedupe_key) WHERE dedupe_key IS NOT NULL DO NOTHING;
            """;
        command.Parameters.AddWithValue("task",taskId);
        command.Parameters.AddWithValue("selected",selectedProposalId);
        await command.ExecuteNonQueryAsync(ct);
    }

    private static async Task<AuthProfile?> ActiveProfile(ProfileStore store, ClaimsPrincipal user, CancellationToken ct) { var profile=await store.EnsureAsync(user,ct);return profile is null or {Status:"suspended" or "deleted"}?null:profile; }
    private static Dictionary<string,string[]>? Validate(ProposalWriteInput input) {var e=new Dictionary<string,string[]>();void A(string k,string v)=>e[k]=[v];if(string.IsNullOrWhiteSpace(input.Approach)||input.Approach.Trim().Length is <80 or >8000)A("approach","Approach must be 80 to 8000 characters.");if(input.Experience?.Trim().Length>4000)A("experience","Experience must be at most 4000 characters.");if(input.CompletionDate is null||input.CompletionDate<=DateOnly.FromDateTime(DateTime.UtcNow))A("completionDate","Choose a future completion date.");return e.Count==0?null:e;}
    private static async Task<TaskLock?> LockedTask(NpgsqlConnection c,NpgsqlTransaction t,Guid id,CancellationToken ct){await using var q=c.CreateCommand();q.Transaction=t;q.CommandText="SELECT id,owner_user_id,status,deadline,EXISTS(SELECT 1 FROM app.task_assignment a WHERE a.task_id=task.id),budget_amount FROM app.task task WHERE id=@id FOR UPDATE;";q.Parameters.AddWithValue("id",id);await using var r=await q.ExecuteReaderAsync(ct);return await r.ReadAsync(ct)?new(r.GetGuid(0),r.GetGuid(1),r.GetString(2),r.IsDBNull(3)?null:r.GetFieldValue<DateTimeOffset>(3),r.GetBoolean(4),r.IsDBNull(5)?null:r.GetDecimal(5)):null;}
    private static async Task<ProposalLock?> LockedProposal(NpgsqlConnection c,NpgsqlTransaction t,Guid id,CancellationToken ct){await using var q=c.CreateCommand();q.Transaction=t;q.CommandText="SELECT p.id,p.task_id,p.solver_user_id,p.status,p.proposed_compensation,t.owner_user_id,EXISTS(SELECT 1 FROM app.task_assignment a WHERE a.proposal_id=p.id),p.pricing_mode,p.offered_amount,p.minimum_amount,p.preferred_amount,p.maximum_amount FROM app.task_proposal p JOIN app.task t ON t.id=p.task_id WHERE p.id=@id FOR UPDATE OF p;";q.Parameters.AddWithValue("id",id);await using var r=await q.ExecuteReaderAsync(ct);return await r.ReadAsync(ct)?new(r.GetGuid(0),r.GetGuid(1),r.GetGuid(2),r.GetString(3),r.IsDBNull(4)?null:r.GetDecimal(4),r.GetGuid(5),r.GetBoolean(6),r.GetString(7),r.IsDBNull(8)?null:r.GetDecimal(8),r.IsDBNull(9)?null:r.GetDecimal(9),r.IsDBNull(10)?null:r.GetDecimal(10),r.IsDBNull(11)?null:r.GetDecimal(11)):null;}
    private static async Task SetProposal(NpgsqlConnection c,NpgsqlTransaction t,Guid id,string status,CancellationToken ct){await using var q=c.CreateCommand();q.Transaction=t;q.CommandText="UPDATE app.task_proposal SET status=@status,updated_at=now(),version=version+1 WHERE id=@id;";q.Parameters.AddWithValue("id",id);q.Parameters.AddWithValue("status",status);await q.ExecuteNonQueryAsync(ct);}
    private static async Task UpdateTaskStatus(NpgsqlConnection c,NpgsqlTransaction t,Guid id,string status,CancellationToken ct){await using var q=c.CreateCommand();q.Transaction=t;q.CommandText="UPDATE app.task SET status=@status,updated_at=now(),version=version+1 WHERE id=@id;";q.Parameters.AddWithValue("id",id);q.Parameters.AddWithValue("status",status);await q.ExecuteNonQueryAsync(ct);}
    private static async Task Activity(NpgsqlConnection c,NpgsqlTransaction t,Guid task,Guid actor,string type,CancellationToken ct){await using var q=c.CreateCommand();q.Transaction=t;q.CommandText="INSERT INTO app.task_activity(task_id,event_type,actor_user_id) VALUES(@task,@actor_type,@actor);";q.Parameters.AddWithValue("task",task);q.Parameters.AddWithValue("actor",actor);q.Parameters.AddWithValue("actor_type",type);await q.ExecuteNonQueryAsync(ct);}
    private static async Task Notify(NpgsqlConnection c,NpgsqlTransaction t,Guid recipient,string type,string title,string body,string entity,Guid id,string link,CancellationToken ct)
    {
        await using var reference=c.CreateCommand();reference.Transaction=t;
        reference.CommandText="SELECT EXISTS(SELECT 1 FROM ref.notification_type WHERE code=@type);";
        reference.Parameters.AddWithValue("type",type);
        if(!(bool)(await reference.ExecuteScalarAsync(ct))!)return;
        await NotificationEndpoints.Add(c,t,recipient,"forge",type,title,body,entity,id,link,
            $"forge:{type}:{entity}:{id:D}",ct);
    }
    private static async Task<bool> IsOwner(NpgsqlConnection c,Guid task,Guid owner,CancellationToken ct){await using var q=c.CreateCommand();q.CommandText="SELECT EXISTS(SELECT 1 FROM app.task WHERE id=@task AND owner_user_id=@owner);";q.Parameters.AddWithValue("task",task);q.Parameters.AddWithValue("owner",owner);return (bool)(await q.ExecuteScalarAsync(ct))!;}
    private static async Task<int> Count(NpgsqlConnection c,string where,Guid user,string? status,CancellationToken ct,Guid? task=null){await using var q=c.CreateCommand();q.CommandText=$"SELECT count(*)::int FROM app.task_proposal p WHERE {where};";q.Parameters.AddWithValue("user",user);if(task is not null)q.Parameters.AddWithValue("task",task.Value);if(status is not null and not "all")q.Parameters.AddWithValue("status",status);return (int)(await q.ExecuteScalarAsync(ct))!;}
    private static async Task<List<ProposalDto>> ReadList(NpgsqlConnection c,string where,Guid user,string? status,int take,int skip,bool ownerView,CancellationToken ct,Guid? task=null){await using var q=c.CreateCommand();q.CommandText=$"""SELECT p.id,p.task_id,p.status,p.approach,p.experience,p.completion_date,p.proposed_compensation,p.currency,p.submitted_at,p.withdrawn_at,p.created_at,t.title,t.slug,t.status,owner.display_name,solver.display_name,a.id,a.status,p.pricing_mode,p.offered_amount,p.minimum_amount,p.preferred_amount,p.maximum_amount,(SELECT f.amount FROM app.forge_price_confirmation f WHERE f.proposal_id=p.id AND f.status='pending'),(SELECT f.id FROM app.forge_price_confirmation f WHERE f.proposal_id=p.id AND f.status='pending') FROM app.task_proposal p JOIN app.task t ON t.id=p.task_id JOIN app.user_profile owner ON owner.user_id=t.owner_user_id JOIN app.user_profile solver ON solver.user_id=p.solver_user_id LEFT JOIN app.task_assignment a ON a.proposal_id=p.id WHERE {where} ORDER BY p.submitted_at DESC NULLS LAST,p.created_at DESC,p.id DESC LIMIT @take OFFSET @skip;""";q.Parameters.AddWithValue("user",user);if(task is not null)q.Parameters.AddWithValue("task",task.Value);if(status is not null and not "all")q.Parameters.AddWithValue("status",status);q.Parameters.AddWithValue("take",take);q.Parameters.AddWithValue("skip",skip);await using var r=await q.ExecuteReaderAsync(ct);var rows=new List<ProposalDto>();while(await r.ReadAsync(ct))rows.Add(new(r.GetGuid(0),r.GetGuid(1),r.GetString(2),r.GetString(3),r.IsDBNull(4)?null:r.GetString(4),r.IsDBNull(5)?null:r.GetFieldValue<DateOnly>(5),r.IsDBNull(6)?null:r.GetDecimal(6),r.GetString(7),r.IsDBNull(8)?null:r.GetFieldValue<DateTimeOffset>(8),r.IsDBNull(9)?null:r.GetFieldValue<DateTimeOffset>(9),r.GetFieldValue<DateTimeOffset>(10),r.GetString(11),r.GetString(12),r.GetString(13),r.GetString(14),ownerView?r.GetString(15):null,r.IsDBNull(16)?null:r.GetGuid(16),r.IsDBNull(17)?null:r.GetString(17),r.GetString(18),r.IsDBNull(19)?null:r.GetDecimal(19),r.IsDBNull(20)?null:r.GetDecimal(20),r.IsDBNull(21)?null:r.GetDecimal(21),r.IsDBNull(22)?null:r.GetDecimal(22),r.IsDBNull(23)?null:r.GetDecimal(23),r.IsDBNull(24)?null:r.GetGuid(24)));return rows;}
    private static async Task<ProposalDto?> ReadById(NpgsqlConnection c,Guid id,Guid user,bool owner,CancellationToken ct){await using var q=c.CreateCommand();q.CommandText="""SELECT p.id,p.task_id,p.status,p.approach,p.experience,p.completion_date,p.proposed_compensation,p.currency,p.submitted_at,p.withdrawn_at,p.created_at,t.title,t.slug,t.status,owner.display_name,solver.display_name,a.id,a.status,p.pricing_mode,p.offered_amount,p.minimum_amount,p.preferred_amount,p.maximum_amount,(SELECT f.amount FROM app.forge_price_confirmation f WHERE f.proposal_id=p.id AND f.status='pending'),(SELECT f.id FROM app.forge_price_confirmation f WHERE f.proposal_id=p.id AND f.status='pending') FROM app.task_proposal p JOIN app.task t ON t.id=p.task_id JOIN app.user_profile owner ON owner.user_id=t.owner_user_id JOIN app.user_profile solver ON solver.user_id=p.solver_user_id LEFT JOIN app.task_assignment a ON a.proposal_id=p.id WHERE p.id=@proposal AND p.solver_user_id=@user;""";q.Parameters.AddWithValue("proposal",id);q.Parameters.AddWithValue("user",user);await using var r=await q.ExecuteReaderAsync(ct);return await r.ReadAsync(ct)?new(r.GetGuid(0),r.GetGuid(1),r.GetString(2),r.GetString(3),r.IsDBNull(4)?null:r.GetString(4),r.IsDBNull(5)?null:r.GetFieldValue<DateOnly>(5),r.IsDBNull(6)?null:r.GetDecimal(6),r.GetString(7),r.IsDBNull(8)?null:r.GetFieldValue<DateTimeOffset>(8),r.IsDBNull(9)?null:r.GetFieldValue<DateTimeOffset>(9),r.GetFieldValue<DateTimeOffset>(10),r.GetString(11),r.GetString(12),r.GetString(13),r.GetString(14),owner?r.GetString(15):null,r.IsDBNull(16)?null:r.GetGuid(16),r.IsDBNull(17)?null:r.GetString(17),r.GetString(18),r.IsDBNull(19)?null:r.GetDecimal(19),r.IsDBNull(20)?null:r.GetDecimal(20),r.IsDBNull(21)?null:r.GetDecimal(21),r.IsDBNull(22)?null:r.GetDecimal(22),r.IsDBNull(23)?null:r.GetDecimal(23),r.IsDBNull(24)?null:r.GetGuid(24)):null;}
    private static async Task<IReadOnlyDictionary<string,int>> ReadSummary(NpgsqlConnection c,string where,Guid actor,CancellationToken ct,Guid? task=null)
    {
        await using var q=c.CreateCommand();q.CommandText=$"SELECT p.status,count(*)::int FROM app.task_proposal p WHERE {where} GROUP BY p.status;";
        q.Parameters.AddWithValue("user",actor);if(task.HasValue)q.Parameters.AddWithValue("task",task.Value);
        await using var r=await q.ExecuteReaderAsync(ct);var counts=new Dictionary<string,int>(StringComparer.Ordinal);
        while(await r.ReadAsync(ct))counts[r.GetString(0)]=r.GetInt32(1);return counts;
    }
    private static IResult Unavailable()=>Results.Problem(statusCode:503,title:"Proposal service unavailable",detail:"The proposal service is temporarily unavailable.");
    private sealed record TaskLock(Guid Id,Guid OwnerId,string Status,DateTimeOffset? Deadline,bool HasAssignment,decimal? Budget);
    private sealed record ProposalLock(Guid Id,Guid TaskId,Guid SolverId,string Status,decimal? Compensation,Guid OwnerId,bool HasAssignment,string Mode,decimal? Offered,decimal? Minimum,decimal? Preferred,decimal? Maximum);
}

public static class TaskProposalRules
{
    private static readonly HashSet<string> OpenTaskStates = ["published","receiving_proposals"];
    private static readonly HashSet<string> PendingProposalStates = ["pending","pending_confirmation"];
    public static bool CanSubmit(string status,DateTimeOffset? deadline,bool assigned)=>!assigned&&OpenTaskStates.Contains(status)&&(!deadline.HasValue||deadline> DateTimeOffset.UtcNow);
    public static bool CanWithdraw(string status,bool assigned)=>!assigned&&PendingProposalStates.Contains(status);
    public static bool CanReview(string status,DateTimeOffset? deadline,bool assigned)=>!assigned&&OpenTaskStates.Contains(status)&&(!deadline.HasValue||deadline>DateTimeOffset.UtcNow);
    public static bool CanResolve(string status)=>PendingProposalStates.Contains(status);
    public static bool IsFilter(string? status)=>string.IsNullOrWhiteSpace(status)||status=="all"||new HashSet<string>(["pending","pending_confirmation","accepted","rejected","withdrawn","completed"]).Contains(status);
}

public sealed record ProposalWriteInput(string? Approach,string? Experience,DateOnly? CompletionDate,decimal? ProposedCompensation,string? PricingMode=null,decimal? MinimumAmount=null,decimal? PreferredAmount=null,decimal? MaximumAmount=null);
public sealed record ProposalDto(Guid Id,Guid TaskId,string Status,string Approach,string? Experience,DateOnly? CompletionDate,decimal? ProposedCompensation,string Currency,DateTimeOffset? SubmittedAt,DateTimeOffset? WithdrawnAt,DateTimeOffset CreatedAt,string TaskTitle,string TaskSlug,string TaskStatus,string OwnerName,string? SolverName,Guid? AssignmentId,string? AssignmentStatus,string PricingMode,decimal? OfferedAmount,decimal? MinimumAmount,decimal? PreferredAmount,decimal? MaximumAmount,decimal? PendingFinalPrice,Guid? ConfirmationId);
public sealed record ProposalPage(IReadOnlyList<ProposalDto> Items,int Total,int Page,int PageSize,IReadOnlyDictionary<string,int> StatusSummary);
