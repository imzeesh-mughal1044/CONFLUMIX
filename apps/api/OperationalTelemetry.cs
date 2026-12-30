using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Conflumix.Api;

/// <summary>BCL metrics only; no public metrics endpoint or identity-valued tags.</summary>
public static class OperationalTelemetry
{
    private static readonly Meter Meter = new("Conflumix.Api", "1.0.0");
    private static readonly Counter<long> Requests = Meter.CreateCounter<long>("conflumix.http.requests", "{request}");
    private static readonly Histogram<double> Duration = Meter.CreateHistogram<double>("conflumix.http.duration", "ms");
    private static readonly UpDownCounter<long> Active = Meter.CreateUpDownCounter<long>("conflumix.http.active", "{request}");
    private static readonly Counter<long> Security = Meter.CreateCounter<long>("conflumix.security.rejections", "{event}");
    private static readonly ObservableGauge<long> Memory = Meter.CreateObservableGauge("conflumix.process.working_set", () => Environment.WorkingSet, "By");
    private static readonly ObservableCounter<double> Cpu = Meter.CreateObservableCounter("conflumix.process.cpu", () => { using var process=Process.GetCurrentProcess();return process.TotalProcessorTime.TotalSeconds; }, "s");

    public static void Started() => Active.Add(1);
    public static void Completed(string route, string method, int status, double elapsedMs)
    {
        method=method is "GET" or "HEAD" or "POST" or "PUT" or "PATCH" or "DELETE" or "OPTIONS" ? method : "OTHER";
        Active.Add(-1);
        var tags = new TagList { { "http.route", route }, { "http.request.method", method }, { "http.response.status_code", status } };
        Requests.Add(1, tags); Duration.Record(elapsedMs, tags);
        var category = status switch { 401 => "authentication", 403 => "authorization", 413 => "body_limit", 422 => "validation", 429 => "rate_limit", _ => null };
        if (category is not null) Security.Add(1, new KeyValuePair<string,object?>("rejection.category",category));
    }
}
