using System.Security.Claims;
using Npgsql;
using NpgsqlTypes;

namespace Conflumix.Api;

public static partial class TaskProposalEndpoints
{
    private static void AddMoney(NpgsqlCommand q,string name,decimal? value) => q.Parameters.Add(name,NpgsqlDbType.Numeric).Value=(object?)value??DBNull.Value;
    private static bool ValidPricing(ProposalWriteInput input,TaskLock task) => ForgePricingRules.ValidAmount(task.Budget) &&
        (input.PricingMode=="offered" && input.ProposedCompensation==task.Budget && input.MinimumAmount is null && input.PreferredAmount is null && input.MaximumAmount is null
         || input.PricingMode=="range" && ForgePricingRules.ValidRange(input.MinimumAmount,input.PreferredAmount,input.MaximumAmount));

    private static async Task CancelOffers(NpgsqlConnection c,NpgsqlTransaction tx,Guid task,CancellationToken ct,Guid? proposal=null)
    {
        await using var q=c.CreateCommand();q.Transaction=tx;q.CommandText="UPDATE app.forge_price_confirmation f SET status='cancelled',decided_at=now() FROM app.task_proposal p WHERE f.proposal_id=p.id AND p.task_id=@task AND f.status='pending'"+(proposal.HasValue?" AND p.id=@proposal;":";");
        q.Parameters.AddWithValue("task",task);if(proposal.HasValue)q.Parameters.AddWithValue("proposal",proposal.Value);await q.ExecuteNonQueryAsync(ct);
    }
    private static async Task FinalizeSelection(NpgsqlConnection c,NpgsqlTransaction tx,TaskLock task,ProposalLock proposal,decimal amount,Guid? confirmation,Guid actor,CancellationToken ct)
    {
        await SetProposal(c,tx,proposal.Id,"accepted",ct);
        await RejectOtherPendingProposals(c,tx,task.Id,proposal.Id,ct);
        await CancelOffers(c,tx,task.Id,ct);
        await using var q=c.CreateCommand();q.Transaction=tx;q.CommandText="""
            INSERT INTO app.task_assignment(task_id,proposal_id,owner_user_id,solver_user_id,agreed_compensation,currency,status,
              pricing_mode,offered_amount,minimum_amount,preferred_amount,maximum_amount,price_confirmation_id)
            VALUES(@task,@proposal,@owner,@solver,@amount,'PKR','active',@mode,@offered,@minimum,@preferred,@maximum,@confirmation) RETURNING id;
            """;
        q.Parameters.AddWithValue("task",task.Id);q.Parameters.AddWithValue("proposal",proposal.Id);q.Parameters.AddWithValue("owner",task.OwnerId);q.Parameters.AddWithValue("solver",proposal.SolverId);q.Parameters.AddWithValue("amount",amount);q.Parameters.AddWithValue("mode",proposal.Mode);
        AddMoney(q,"offered",proposal.Offered);AddMoney(q,"minimum",proposal.Minimum);AddMoney(q,"preferred",proposal.Preferred);AddMoney(q,"maximum",proposal.Maximum);
        q.Parameters.Add("confirmation",NpgsqlDbType.Uuid).Value=(object?)confirmation??DBNull.Value;
        var assignment=(Guid)(await q.ExecuteScalarAsync(ct))!;
        await UpdateTaskStatus(c,tx,task.Id,"solver_selected",ct);await Activity(c,tx,task.Id,actor,"solver_selected",ct);
        await Notify(c,tx,proposal.SolverId,"proposal_selected","Assignment confirmed","Your proposal and final price are agreed.","task_assignment",assignment,$"/dashboard/tasks/work/{task.Id}",ct);
    }
    private static async Task<IResult> ConfirmPrice(Guid taskId,Guid proposalId,PriceDecisionInput input,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var profile=await ActiveProfile(profiles,user,ct);if(profile is null)return Results.Unauthorized();if(db.DataSource is null)return Unavailable();
        await using var c=await db.DataSource.OpenConnectionAsync(ct);await using var tx=await c.BeginTransactionAsync(ct);
        try {
            var task=await LockedTask(c,tx,taskId,ct);if(task is null)return Results.NotFound();
            var proposal=await LockedProposal(c,tx,proposalId,ct);if(proposal is null||proposal.TaskId!=taskId||proposal.SolverId!=profile.AccountId)return Results.NotFound();
            if(proposal.Status!="pending_confirmation"||!TaskProposalRules.CanReview(task.Status,task.Deadline,task.HasAssignment))return Results.Conflict(new {error="This confirmation is no longer available. Refresh your proposals."});
            Guid id;decimal amount;
            await using(var q=c.CreateCommand()){
                q.Transaction=tx;q.CommandText="SELECT id,amount FROM app.forge_price_confirmation WHERE proposal_id=@proposal AND status='pending' FOR UPDATE;";q.Parameters.AddWithValue("proposal",proposalId);
                await using var r=await q.ExecuteReaderAsync(ct);if(!await r.ReadAsync(ct))return Results.Conflict(new {error="No pending price confirmation exists."});id=r.GetGuid(0);amount=r.GetDecimal(1);
            }
            if(input.ConfirmationId!=id)return Results.Conflict(new {error="This price offer changed. Refresh before confirming."});
            if(input.Accept&&(!ForgePricingRules.ValidAmount(amount)||proposal.Mode=="range"&&!ForgePricingRules.Eligible(proposal.Minimum!.Value,proposal.Maximum!.Value,amount)))return Results.Conflict(new {error="The proposed amount is no longer eligible."});
            await using(var q=c.CreateCommand()){
                q.Transaction=tx;q.CommandText="UPDATE app.forge_price_confirmation SET status=@status,decided_at=now() WHERE id=@id AND status='pending';";
                q.Parameters.AddWithValue("status",input.Accept?"accepted":"declined");q.Parameters.AddWithValue("id",id);await q.ExecuteNonQueryAsync(ct);
            }
            if(input.Accept)await FinalizeSelection(c,tx,task,proposal,amount,id,profile.AccountId,ct);
            else {
                await using var q=c.CreateCommand();q.Transaction=tx;q.CommandText="UPDATE app.task_proposal SET status='withdrawn',withdrawn_at=now(),updated_at=now(),version=version+1 WHERE id=@id;";q.Parameters.AddWithValue("id",proposalId);await q.ExecuteNonQueryAsync(ct);
                await Notify(c,tx,task.OwnerId,"proposal_withdrawn","Price declined","The solver declined the proposed final price and withdrew their proposal.","task_proposal",proposalId,$"/dashboard/tasks/posted/{taskId}/proposals",ct);
            }
            await Activity(c,tx,taskId,profile.AccountId,input.Accept?"price_accepted":"price_declined",ct);await tx.CommitAsync(ct);
            return Results.Ok(new {id=proposalId,status=input.Accept?"accepted":"withdrawn"});
        }catch(PostgresException error)when(error.SqlState=="23505"){await tx.RollbackAsync(ct);return Results.Conflict(new {error="An assignment or decision already exists. Refresh before continuing."});}
    }
}
public sealed record ProposalSelectionInput(decimal? FinalPrice);
public sealed record PriceDecisionInput(Guid ConfirmationId,bool Accept);
