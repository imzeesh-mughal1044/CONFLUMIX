using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Conflumix.Api;

public static class AnalyticsRateLimiting
{
    public const string Policy = "analytical-reports";
    public const string WorkspacePolicy = "seller-workspace-reads";
    public static RateLimitPartition<string> Partition(HttpContext context) => RateLimitPartition.GetFixedWindowLimiter(
        "analytical-reports:" + (context.User.FindFirst("sub")?.Value ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 });
    public static RateLimitPartition<string> WorkspacePartition(HttpContext context) => RateLimitPartition.GetFixedWindowLimiter(
        "seller-workspace:" + (context.User.FindFirst("sub")?.Value ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 });

    public static void Configure(RateLimiterOptions options)
    {
        options.AddPolicy(Policy, Partition);
        options.AddPolicy(WorkspacePolicy, WorkspacePartition);
        options.OnRejected = (context, _) =>
        {
            if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retry))
                context.HttpContext.Response.Headers.RetryAfter = Math.Max(1, (int)Math.Ceiling(retry.TotalSeconds)).ToString(System.Globalization.CultureInfo.InvariantCulture);
            return ValueTask.CompletedTask;
        };
    }
}
