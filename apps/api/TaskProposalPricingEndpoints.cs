using System.Security.Claims;
using Npgsql;
using NpgsqlTypes;

namespace Conflumix.Api;

public static partial class TaskProposalEndpoints
{
    private static IResult PriceNotificationsUnavailable()=>Results.Problem(statusCode:503,
        title:"FORGE price notifications unavailable",
        detail:"The price notification reference contract is not ready. No negotiation change was committed. Please retry after the API configuration has been verified.");

    // Reads amounts, currency, participants and confirmation identity from the
    // successful persisted transition in the caller's transaction. No snapshots
    // are inferred, and a pending confirmation never produces an assignment notice.
    private static async Task<bool> NotifyPrice(NpgsqlConnection c,NpgsqlTransaction tx,Guid confirmation,string type,CancellationToken ct)
    {
        var expected=type switch {"task_price_proposed"=>"pending","task_price_confirmed"=>"accepted","task_price_declined"=>"declined",_=>throw new ArgumentOutOfRangeException(nameof(type))};
        await using var q=c.CreateCommand();q.Transaction=tx;q.Parameters.AddWithValue("type",type);
        q.CommandText="SELECT EXISTS(SELECT 1 FROM ref.notification_type WHERE code=@type);";
        if(!(bool)(await q.ExecuteScalarAsync(ct))!)return false;
        q.Parameters.Clear();q.Parameters.AddWithValue("confirmation",confirmation);q.Parameters.AddWithValue("expected",expected);
        q.CommandText="""
            SELECT f.amount,p.currency,p.task_id,p.solver_user_id,t.owner_user_id,t.title
            FROM app.forge_price_confirmation f JOIN app.task_proposal p ON p.id=f.proposal_id JOIN app.task t ON t.id=p.task_id
            WHERE f.id=@confirmation AND f.status=@expected AND f.proposed_by=t.owner_user_id
              AND ((@expected='pending' AND p.status='pending_confirmation')
                OR (@expected='declined' AND p.status='withdrawn')
                OR (@expected='accepted' AND p.status='accepted' AND EXISTS(
                    SELECT 1 FROM app.task_assignment a WHERE a.price_confirmation_id=f.id AND a.proposal_id=p.id AND a.task_id=p.task_id)));
            """;
        decimal amount;string currency,title;Guid task,solver,owner;
        await using(var r=await q.ExecuteReaderAsync(ct)){
            if(!await r.ReadAsync(ct))return false;
            amount=r.GetDecimal(0);currency=r.GetString(1).Trim();task=r.GetGuid(2);solver=r.GetGuid(3);owner=r.GetGuid(4);title=r.GetString(5);
        }
        var notice=BuildPriceNotice(type,confirmation,task,solver,owner,amount,currency,title);
        await NotificationEndpoints.Add(c,tx,notice.Recipient,"forge",type,notice.Title,notice.Body,
            "task_price_confirmation",confirmation,notice.Link,notice.Dedupe,ct);
        return true;
    }
    private sealed record PriceNotice(Guid Recipient,string Title,string Body,string Link,string Dedupe);
    private static PriceNotice BuildPriceNotice(string type,Guid confirmation,Guid task,Guid solver,Guid owner,decimal amount,string currency,string title)
    {
        if(type is not ("task_price_proposed" or "task_price_confirmed" or "task_price_declined"))throw new ArgumentOutOfRangeException(nameof(type));
        var value=$"{currency} {amount.ToString("N2",System.Globalization.CultureInfo.GetCultureInfo("en-PK"))}";
        var heading=type switch {"task_price_proposed"=>"Confirm proposed compensation","task_price_confirmed"=>"Compensation confirmed",_=>"Compensation declined"};
        var message=type switch {
            "task_price_proposed"=>$"The publisher proposed {value} for {title}. Confirm or decline the offer; work begins only after agreement.",
            "task_price_confirmed"=>$"The solver confirmed {value} for {title}. The agreed assignment is now available.",
            _=>$"The solver declined {value} for {title} and withdrew the proposal. You can review other proposals."};
        var link=type switch {"task_price_proposed"=>"/dashboard/tasks/proposals?status=pending_confirmation","task_price_confirmed"=>$"/dashboard/tasks/work/{task}",_=>$"/dashboard/tasks/posted/{task}/proposals"};
        return new(type=="task_price_proposed"?solver:owner,heading,message,link,$"forge:{type}:task_price_confirmation:{confirmation:D}");
    }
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
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);await using var tx=await c.BeginTransactionAsync(ct);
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
            await Activity(c,tx,taskId,profile.AccountId,input.Accept?"price_accepted":"price_declined",ct);
            if(!await NotifyPrice(c,tx,id,input.Accept?"task_price_confirmed":"task_price_declined",ct))return PriceNotificationsUnavailable();
            await tx.CommitAsync(ct);
            return Results.Ok(new {id=proposalId,status=input.Accept?"accepted":"withdrawn"});
        }catch(PostgresException error)when(error.SqlState=="23505"){await tx.RollbackAsync(ct);return Results.Conflict(new {error="An assignment or decision already exists. Refresh before continuing."});}
    }
}
public sealed record ProposalSelectionInput(decimal? FinalPrice);
public sealed record PriceDecisionInput(Guid ConfirmationId,bool Accept);
