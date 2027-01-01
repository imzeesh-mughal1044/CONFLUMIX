using System.Diagnostics;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Conflumix.Api;

/// <summary>Baseline controls supplement, and never replace, domain ownership policies.</summary>
public static class ApiRequestProtection
{
    public static RateLimitPartition<string> Partition(HttpContext context)
    {
        // A lightweight platform liveness probe must not compete with browsing.
        // Database readiness still has a bounded budget.
        if (context.Request.Path == "/health") return RateLimitPartition.GetNoLimiter("liveness");
        var subject = context.User.FindFirst("sub")?.Value;
        // Do not trust a caller-controlled X-Forwarded-For header. Trusted proxy
        // topology is a separate deployment decision; shared edges need review.
        var identity = subject is null
            ? "network:" + (context.Connection.RemoteIpAddress?.ToString() ?? "unknown")
            : "account:" + subject;
        var readiness = context.Request.Path == "/health/db";
        return RateLimitPartition.GetFixedWindowLimiter((readiness ? "readiness:" : "api:") + identity, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = readiness ? 30 : subject is null ? 600 : 240,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
        });
    }

    public static void Configure(RateLimiterOptions options)
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(Partition);
    }

    public static IApplicationBuilder UseApiRequestProtection(this IApplicationBuilder app)
    {
        var logger = app.ApplicationServices.GetRequiredService<ILoggerFactory>().CreateLogger("Conflumix.Api.Requests");
        return app.Use(async (context, next) =>
        {
            var started = Stopwatch.GetTimestamp();
            var reference = Activity.Current?.TraceId.ToHexString() ?? Guid.NewGuid().ToString("N");
            context.Items["Conflumix.RequestReference"] = reference;
            OperationalTelemetry.Started();
            context.Response.OnStarting(() =>
            {
                context.Response.Headers.XContentTypeOptions = "nosniff";
                context.Response.Headers.XFrameOptions = "DENY";
                context.Response.Headers["X-Conflumix-Request-Id"] = reference;
                context.Response.Headers["Referrer-Policy"] = "no-referrer";
                if (context.User.Identity?.IsAuthenticated == true ||
                    context.GetEndpoint()?.Metadata.GetOrderedMetadata<IAuthorizeData>().Count > 0 ||
                    context.Request.Path.StartsWithSegments("/api/auth") ||
                    context.Request.Path.StartsWithSegments("/health") ||
                    !HttpMethods.IsGet(context.Request.Method))
                    context.Response.Headers.CacheControl = "private, no-store";
                return Task.CompletedTask;
            });
            int? failedStatus = null;
            try { await next(context); }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            { failedStatus = 499; throw; }
            catch { failedStatus = 500; throw; }
            finally
            {
                // Route patterns exclude query strings, body content, credentials
                // and concrete account/object identifiers. No Authorization/cookies.
                var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? "unmatched";
                var elapsed = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
                var status = failedStatus ?? context.Response.StatusCode;
                var method=context.Request.Method is "GET" or "HEAD" or "POST" or "PUT" or "PATCH" or "DELETE" or "OPTIONS" ? context.Request.Method : "OTHER";
                OperationalTelemetry.Completed(route, method, status, elapsed);
                logger.LogInformation("HTTP {Method} {Route} returned {StatusCode} at {UtcTime:o} in {ElapsedMs:F1}ms; reference {Reference}",
                    method, route, status, DateTimeOffset.UtcNow, elapsed,
                    reference);
            }
        });
    }
}
