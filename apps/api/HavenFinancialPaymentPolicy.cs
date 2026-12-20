namespace Conflumix.Api;

// Provider observations never imply disbursement or physical fulfillment.
public static class HavenFinancialPaymentPolicy
{
    public static (string? Attempt,string? Payment) Observe(string state,bool matches,bool latest)
    {
        if(!matches || !latest && state=="TRACKER_ENDED")return ("reconciliation_required","reconciliation_required");
        if(!latest)return (null,null);
        return state switch {
            "TRACKER_ENDED" => ("confirmed","sandbox_confirmed"),
            "TRACKER_CANCELLED" => ("cancelled","sandbox_cancelled"),
            "TRACKER_EXPIRED" => ("expired","sandbox_expired"),
            "TRACKER_REVERSED" or "TRACKER_VOIDED" => ("failed","sandbox_failed"),
            "TRACKER_STARTED" or "TRACKER_AUTHENTICATED" => ("pending","pending_sandbox"),
            _ => (null,null)
        };
    }
}
