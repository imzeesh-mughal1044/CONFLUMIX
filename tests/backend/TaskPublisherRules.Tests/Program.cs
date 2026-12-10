using Conflumix.Api;

var states = new[] { "draft", "published", "receiving_proposals", "under_review", "solver_selected", "in_progress", "submitted", "revision", "completed", "closed", "cancelled", "expired", "disputed" };
foreach (var state in states)
{
    var edit = new[] { "draft", "published", "receiving_proposals" }.Contains(state);
    var close = new[] { "published", "receiving_proposals", "under_review" }.Contains(state);
    if (TaskPublisherRules.CanAuthor(state, false) != edit || TaskPublisherRules.CanClose(state, false) != close)
        throw new Exception($"Unexpected eligibility for {state}");
    if (TaskPublisherRules.CanAuthor(state, true) || TaskPublisherRules.CanClose(state, true))
        throw new Exception($"Assigned task was mutable in {state}");
}
Console.WriteLine("Publisher lifecycle checks passed for all 13 states, with and without assignment.");

var deadline = DateTimeOffset.UtcNow.AddDays(1);
if (!TaskProposalRules.CanSubmit("published", deadline, false) || !TaskProposalRules.CanSubmit("receiving_proposals", deadline, false))
    throw new Exception("Open task states must accept a proposal.");
foreach (var status in states.Where(x => x is not "published" and not "receiving_proposals"))
    if (TaskProposalRules.CanSubmit(status, deadline, false)) throw new Exception($"{status} incorrectly accepts proposals.");
if (TaskProposalRules.CanSubmit("published", deadline, true) || TaskProposalRules.CanSubmit("published", DateTimeOffset.UtcNow.AddSeconds(-1), false))
    throw new Exception("Assigned or expired tasks must not accept proposals.");
if (!TaskProposalRules.CanWithdraw("pending", false) || TaskProposalRules.CanWithdraw("accepted", false) || TaskProposalRules.CanWithdraw("pending", true))
    throw new Exception("Withdrawal lifecycle validation failed.");
if (!TaskProposalRules.CanResolve("pending") || TaskProposalRules.CanResolve("withdrawn") || !TaskProposalRules.IsFilter("rejected") || TaskProposalRules.IsFilter("unknown"))
    throw new Exception("Proposal transition/filter validation failed.");
Console.WriteLine("Proposal lifecycle and filter checks passed.");
