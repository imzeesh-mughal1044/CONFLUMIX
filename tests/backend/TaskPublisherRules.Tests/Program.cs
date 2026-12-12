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

// Lead-approved decimal negotiation model: eligibility is independent of preference.
foreach(var values in new[]{(6000m,7500m,9000m),(10m,10m,20m),(10m,20m,20m),(10m,10m,10m)})
{
 var (low,wish,high)=values;
 if(!ForgePricingRules.ValidRange(low,wish,high)||ForgePricingRules.Preference(low,wish,high,wish)!=1m)throw new Exception("Preferred/equal-boundary score failed");
 foreach(var price in new[]{low,(low+high)/2m,high})if(ForgePricingRules.Preference(low,wish,high,price) is not (>=0m and <=1m))throw new Exception("Eligible preference out of bounds");
 if(ForgePricingRules.Preference(low,wish,high,low-1m)!=null||ForgePricingRules.Preference(low,wish,high,high+1m)!=null)throw new Exception("Out-of-range price accepted");
}
if(ForgePricingRules.Preference(6000,7500,9000,7000)!=2m/3m||ForgePricingRules.ValidAmount(0)||ForgePricingRules.ValidAmount(1.001m)||ForgePricingRules.ValidRange(10,9,20)||!ForgePricingRules.ValidAmount(ForgePricingRules.Maximum))throw new Exception("Monetary precision/range validation failed");
if(!TaskProposalRules.CanWithdraw("pending_confirmation",false)||TaskProposalRules.CanWithdraw("pending_confirmation",true))throw new Exception("Pending confirmation withdrawal lifecycle failed");
Console.WriteLine("Decimal pricing, equal bounds, range eligibility, preference and pending confirmation rules passed.");

if(!ForgePricingRules.ImmediateAgreement("offered",5000,5000,5000)||ForgePricingRules.ImmediateAgreement("offered",5000,6000,5000)||ForgePricingRules.ImmediateAgreement("offered",5000,5000,5500)||ForgePricingRules.ImmediateAgreement("range",5000,5000,5000)||ForgePricingRules.ImmediateAgreement("offered",null,null,null))throw new Exception("Changed-price confirmation protection failed");
Console.WriteLine("Exact offered-price versus changed/negotiated price confirmation eligibility passed.");

foreach(var (amount,eligible) in new[]{(500m,false),(2499m,false),(2500m,true),(3000m,true),(3500m,true),(4000m,true),(4001m,false)})
 if(ForgePricingRules.Eligible(2500,4000,amount)!=eligible)throw new Exception("Final audit price eligibility matrix failed");
if(ForgePricingRules.Preference(2500,3500,4000,2500)!=0||ForgePricingRules.Preference(2500,3500,4000,3000)!=0.5m||ForgePricingRules.Preference(2500,3500,4000,3500)!=1||ForgePricingRules.Preference(2500,3500,4000,4000)!=0)throw new Exception("Final audit preference matrix failed");
Console.WriteLine("PASS: 7 final-audit backend price eligibility cases and 4 exact preference-score points.");
