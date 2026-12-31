namespace Conflumix.Api;

// Error classification only. Retains the exact existing 120-second SQL gate and
// transaction-time semantics; never relabels stale/snapshot-old results as fresh.
public static class HavenMatchingFreshness
{
    public const int MaximumAgeSeconds = 120;
    public const string FreshSql = "SELECT EXISTS(SELECT 1 FROM app.haven_matching_state WHERE completed_at>now()-interval '2 minutes')";
    public static IResult Unavailable(HttpContext context, bool ready)
    {
        context.Response.Headers.CacheControl = "private,no-store";
        context.Response.Headers.RetryAfter = "2";
        return Results.Problem(statusCode:503,
            title: ready ? "Matching evaluation is stale" : "Matching evaluation is not ready",
            detail: ready ? "A current evaluation is required before interpreting matches. Stale results are not zero activity."
                : "The matching evaluation dependency is unavailable. Retry shortly.",
            extensions:new Dictionary<string,object?>
            {
                ["errorCode"] = ready ? "matching_evaluation_stale" : "matching_evaluation_not_ready",
                ["maximumAgeSeconds"] = MaximumAgeSeconds,
            });
    }
}
