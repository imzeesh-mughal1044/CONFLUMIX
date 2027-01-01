using System.Diagnostics;
using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Conflumix.Api;

/// <summary>Server-derived scope only; never forward a caller-supplied cache scope.</summary>
public sealed class AnalyticsContextHandler(IHttpContextAccessor accessor, ILogger<AnalyticsContextHandler> logger) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.Headers.Remove("X-Conflumix-Analytics-Scope");
        var context = accessor.HttpContext;
        request.Headers.Remove("X-Conflumix-Request-Id");
        if (context?.Items["Conflumix.RequestReference"] is string reference)
            request.Headers.Add("X-Conflumix-Request-Id", reference);
        var subject = context?.User.FindFirstValue("sub");
        if (context?.User.Identity?.IsAuthenticated == true && Guid.TryParse(subject, out var id))
            request.Headers.Add("X-Conflumix-Analytics-Scope", id.ToString("D", CultureInfo.InvariantCulture));
        else request.Headers.Add("X-Conflumix-Analytics-Scope", "public");
        var watch = Stopwatch.StartNew();
        try {
            var response = await base.SendAsync(request, cancellationToken);
            logger.LogInformation("Analytics dependency returned {Status} in {ElapsedMs:F1}ms", (int)response.StatusCode, watch.Elapsed.TotalMilliseconds);
            return response;
        } catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) {
            logger.LogInformation("Analytics dependency cancelled after {ElapsedMs:F1}ms", watch.Elapsed.TotalMilliseconds);
            throw;
        } catch (HttpRequestException) {
            logger.LogWarning("Analytics dependency unavailable after {ElapsedMs:F1}ms", watch.Elapsed.TotalMilliseconds);
            throw;
        }
    }
}
