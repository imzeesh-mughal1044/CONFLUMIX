using System.Text.Json;
using Conflumix.Api;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

internal static class OperationalLoggingChecks
{
    internal static int Run()
    {
        var checks = 0;
        void Check(bool value) { if (!value) throw new Exception("Operational logging privacy invariant failed"); checks++; }
        string Render(string category, params KeyValuePair<string, object?>[] values) {
            using var output = new StringWriter();
            var entry = new LogEntry<KeyValuePair<string, object?>[]>(LogLevel.Error, category, new EventId(7), values,
                new InvalidOperationException("private-password=fixture\r\nforged-event"), (_, _) => "private-token/response-body");
            new SafeOperationalConsoleFormatter().Write(entry, null, output);
            return output.ToString();
        }
        var framework = Render("System.Net.Http.HttpClient", new KeyValuePair<string, object?>("RequestUri", "https://private.invalid/?token=fixture"));
        Check(!framework.Contains("private-"));
        using (var parsed = JsonDocument.Parse(framework)) {
            Check(parsed.RootElement.GetProperty("ExceptionCategory").GetString() == "InvalidOperationException");
            Check(parsed.RootElement.GetProperty("State").EnumerateObject().Count() == 0);
            Check(parsed.RootElement.GetProperty("Service").GetString() == "api");
            Check(parsed.RootElement.GetProperty("Timestamp").GetDateTimeOffset().Offset == TimeSpan.Zero);
        }
        var application = Render("Conflumix.Api.Requests", new("StatusCode", 401), new("Route", "/safe/{id}\r\nforged"),
            new("Authorization", "private-token"), new("Password", "private-password"), new("RouteBody", new { password = "private-password" }));
        Check(!application.Contains("private-"));
        Check(application.Count(c => c == '\n') == 1);
        using (var parsed = JsonDocument.Parse(application)) {
            Check(parsed.RootElement.GetProperty("State").GetProperty("StatusCode").GetInt32() == 401);
            Check(!parsed.RootElement.GetProperty("State").GetProperty("Route").GetString()!.Contains('\r'));
        }
        Check(SafeOperationalConsoleFormatter.Bounded(new string('x', 10000)).Length == 256);
        using (var known = JsonDocument.Parse(Render("Conflumix.Api.SafepayEventWorker",
                   new KeyValuePair<string, object?>("{OriginalFormat}", "Safepay reporter lookup failed for a verified webhook event; retrying later."))))
            Check(known.RootElement.GetProperty("State").GetProperty("OperationalEvent").GetString() == "payment_reporter_lookup_failed");
        foreach (var expected in new[] { "cancelled", "failed", "committed", "lock_busy" }) {
            var logs = new CycleLogs();
            using (var cycle = new HavenMatchingCycle("worker", logs)) {
                if (expected is "committed" or "lock_busy") cycle.Outcome(expected);
                if (expected != "lock_busy") cycle.Failed(expected == "cancelled" ? new OperationCanceledException() : new InvalidOperationException("private-failure"));
            }
            using var report = JsonDocument.Parse(logs.Report!);
            Check(report.RootElement.GetProperty("outcome").GetString() == expected);
            var rendered = Render("Conflumix.Api.HavenMatchingWorker", new KeyValuePair<string, object?>("Report", logs.Report),
                new KeyValuePair<string, object?>("{OriginalFormat}", "HAVEN matching cycle {Report}"));
            using var encoded = JsonDocument.Parse(rendered);
            Check(encoded.RootElement.GetProperty("State").GetProperty("Report").GetString() == logs.Report);
            Check(encoded.RootElement.GetProperty("Message").GetString()!.StartsWith("HAVEN matching cycle ", StringComparison.Ordinal));
        }
        using (var registration = JsonDocument.Parse(Render("Conflumix.Api", new("Count", 1), new("ProcessId", 7),
                   new("{OriginalFormat}", "HAVEN worker registration count {Count}; process {ProcessId}."))))
            Check(registration.RootElement.GetProperty("Message").GetString()!.StartsWith("HAVEN worker registration count ", StringComparison.Ordinal) &&
                  registration.RootElement.GetProperty("State").GetProperty("Count").GetInt32() == 1);
        var parallel = Enumerable.Range(0, 64).AsParallel().Select(_ => Render("Conflumix.Api.Requests", new KeyValuePair<string, object?>("StatusCode", 200))).ToArray();
        Check(parallel.All(value => JsonDocument.Parse(value).RootElement.GetProperty("State").GetProperty("StatusCode").GetInt32() == 200));
        var context = new Microsoft.AspNetCore.Http.DefaultHttpContext();
        context.Items["Conflumix.RequestReference"] = new string('a', 32);
        var probe = new HeaderProbe();
        using (var handler = new AnalyticsContextHandler(new Microsoft.AspNetCore.Http.HttpContextAccessor { HttpContext = context },
                   Microsoft.Extensions.Logging.Abstractions.NullLogger<AnalyticsContextHandler>.Instance) { InnerHandler = probe })
        using (var client = new HttpClient(handler)) {
            client.DefaultRequestHeaders.Add("X-Conflumix-Request-Id", "untrusted-reference");
            client.DefaultRequestHeaders.Add("X-Conflumix-Analytics-Scope", "untrusted-owner");
            using var response = client.GetAsync("http://fixture.invalid").GetAwaiter().GetResult();
            Check(probe.Reference == new string('a', 32));
            Check(probe.Scope == "public");
        }
        var watch = System.Diagnostics.Stopwatch.StartNew();
        long bytes = 0;
        for (var i = 0; i < 1000; i++) bytes += Render("Conflumix.Api.Requests", new KeyValuePair<string, object?>("StatusCode", 200)).Length;
        Console.WriteLine($"MEASUREMENT:1000 isolated in-memory formatter fixtures {watch.Elapsed.TotalMilliseconds:F2}ms,{bytes} UTF16 characters; excludes console I/O and production load.");
        return checks;
    }

    private sealed class HeaderProbe : HttpMessageHandler
    {
        internal string? Reference;
        internal string? Scope;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Reference = request.Headers.GetValues("X-Conflumix-Request-Id").Single();
            Scope = request.Headers.GetValues("X-Conflumix-Analytics-Scope").Single();
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK));
        }
    }

    private sealed class CycleLogs : ILogger
    {
        internal string? Report;
        public bool IsEnabled(LogLevel level) => true;
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (state is IEnumerable<KeyValuePair<string, object?>> fields)
                Report = fields.FirstOrDefault(field => field.Key == "Report").Value as string;
        }
    }
}
