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
