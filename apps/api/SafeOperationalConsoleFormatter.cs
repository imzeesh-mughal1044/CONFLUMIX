using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Console;

namespace Conflumix.Api;

/// <summary>One console boundary, including framework/dependency records. Never formats raw exceptions or arbitrary state.</summary>
public sealed class SafeOperationalConsoleFormatter() : ConsoleFormatter("conflumix-safe-json")
{
    private static readonly Dictionary<string, string> Events = new(StringComparer.Ordinal) {
        ["No browser origins are configured; CORS will block browser API calls."] = "cors_origins_missing",
        ["Scanner startup enabled {ScannerEnabled}."] = "scanner_startup",
        ["HAVEN worker registration count {Count}; process {ProcessId}."] = "matching_worker_registration",
        ["Safepay tracker, amount or currency mismatch for order {OrderId}."] = "payment_verification_mismatch",
        ["Safepay reporter lookup failed for a verified webhook event; retrying later."] = "payment_reporter_lookup_failed",
        ["Safepay webhook rejected because its signing secret is not configured."] = "webhook_configuration_missing",
        ["Expired reservation still needs Safepay reporter verification."] = "payment_reconciliation_pending"
    };
    private static readonly HashSet<string> Fields = new(StringComparer.Ordinal) {
        "Method", "Route", "Status", "StatusCode", "ElapsedMs", "UtcTime", "Utc", "Reference", "Category", "SqlState",
        "Dependency", "Verdict", "ScannerEnabled", "Count", "ProcessId", "ScheduledEnabled", "Used", "Idle", "Maximum", "WorkingSetBytes", "CpuSeconds",
        "QueryCount", "QuerySeconds", "QueryMax", "AcquisitionCount", "AcquireSeconds", "AcquireMax", "FailedCommands",
        "FailedAcquisitions", "PoolTimeouts", "PendingRentals", "SecurityEvent", "FailureType", "Operation"
    };
    public static string Bounded(string value, int maximum = 256) =>
        new(value.Take(maximum).Select(c => char.IsControl(c) ? '_' : c).ToArray());

    public override void Write<TState>(in LogEntry<TState> entry, IExternalScopeProvider? scopes, TextWriter writer)
    {
        var state = new Dictionary<string, object?>();
        var marker = "";
        var application = entry.Category.StartsWith("Conflumix.Api.", StringComparison.Ordinal) ||
            entry.Category is "Conflumix.Api" or "HavenMatchingRefresh" or "HavenFinancialPayment";
        if (application && entry.State is IEnumerable<KeyValuePair<string, object?>> values)
            foreach (var (key, value) in values.Take(64)) {
                // Only reviewed literal templates map to stable event codes. Never render arbitrary messages.
                if (key == "{OriginalFormat}" && value is string template && template.Length <= 512 && Events.TryGetValue(template, out var eventCode))
                    state["OperationalEvent"] = eventCode;
                if (key == "{OriginalFormat}" && value is string knownTemplate && knownTemplate.Length <= 512)
                    marker = knownTemplate switch {
                        "HAVEN matching cycle {Report}" => "HAVEN matching cycle ",
                        "HAVEN matching lock observation {Report}" => "HAVEN matching lock observation ",
                        "HAVEN worker registration count {Count}; process {ProcessId}." => "HAVEN worker registration count ",
                        _ => marker
                    };
                if (Fields.Contains(key)) state[key] = value switch {
                    string text => Bounded(text), Enum code => Bounded(code.ToString(), 80), bool or int or long => value,
                    double number when double.IsFinite(number) => number,
                    float number when float.IsFinite(number) => number,
                    DateTimeOffset time => time.ToUniversalTime(), DateTime time => time.ToUniversalTime(),
                    _ => null
                };
                // Existing evaluator reports have a fixed code-owned schema and a 4096-command bound.
                // Preserve their exact JSON string contract for the Configuration08B evidence reader.
                if (key == "Report" && value is string report && report.Length <= 1024 * 1024 &&
                    entry.Category is "Conflumix.Api.HavenMatchingWorker" or "HavenMatchingRefresh")
                    state[key] = report;
                if (key == "LeaseSources" && value is string sources && sources.Length <= 16384 &&
                    entry.Category == "Conflumix.Api.DatabasePoolTelemetry") state[key] = sources;
            }
        // Metadata is useful even when an unreviewed dependency message/state is withheld.
        if (marker.StartsWith("HAVEN matching ", StringComparison.Ordinal) && !state.ContainsKey("Report")) marker = "";
        var record = new {
            Timestamp = DateTimeOffset.UtcNow, LogLevel = entry.LogLevel.ToString(), Service = "api",
            Category = Bounded(entry.Category, 128), EventId = entry.EventId.Id, Message = marker,
            Reference = Activity.Current?.TraceId.ToHexString(),
            ExceptionCategory = entry.Exception is null ? null : Bounded(entry.Exception.GetType().Name, 80), State = state
        };
        writer.WriteLine(JsonSerializer.Serialize(record));
    }
}
