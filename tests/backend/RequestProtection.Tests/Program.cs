using System.Net;
using System.Security.Claims;
using Conflumix.Api;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

var checks = OperationalLoggingChecks.Run();
void Check(bool valid, string label) { if (!valid) throw new Exception(label); checks++; }
DefaultHttpContext Context(string? subject = null, string path = "/api/test")
{
    var c = new DefaultHttpContext(); c.Request.Path = path; c.Connection.RemoteIpAddress = IPAddress.Loopback;
    if (subject is not null) c.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", subject)], "fixture"));
    return c;
}
var first = ApiRequestProtection.Partition(Context("first"));
using var limiter = first.Factory(first.PartitionKey);
using (var allowed = limiter.AttemptAcquire(240)) Check(allowed.IsAcquired, "Normal account baseline remains available");
using (var denied = limiter.AttemptAcquire()) Check(!denied.IsAcquired, "Account baseline is bounded");
var second = ApiRequestProtection.Partition(Context("second"));
Check(first.PartitionKey != second.PartitionKey, "Account partitions remain isolated");
var anonymous = Context(); var original = ApiRequestProtection.Partition(anonymous);
anonymous.Request.Headers["X-Forwarded-For"] = "198.51.100.5";
Check(original.PartitionKey == ApiRequestProtection.Partition(anonymous).PartitionKey, "Untrusted forwarding header cannot change a partition");
using (var publicLimiter = original.Factory(original.PartitionKey))
{
    using (var allowed = publicLimiter.AttemptAcquire(600)) Check(allowed.IsAcquired, "Public baseline accommodates media and browsing");
    using (var denied = publicLimiter.AttemptAcquire()) Check(!denied.IsAcquired, "Public baseline is bounded");
}
var readiness = ApiRequestProtection.Partition(Context(path: "/health/db"));
Check(readiness.PartitionKey != original.PartitionKey, "Database readiness has an independent budget");
using (var dbLimiter = readiness.Factory(readiness.PartitionKey))
{
    using (var allowed = dbLimiter.AttemptAcquire(30)) Check(allowed.IsAcquired, "Thirty readiness checks are available");
    using (var denied = dbLimiter.AttemptAcquire()) Check(!denied.IsAcquired, "Readiness cannot consume unbounded database slots");
}
var health = ApiRequestProtection.Partition(Context(path: "/health"));
using (var healthLimiter = health.Factory(health.PartitionKey))
using (var healthy = healthLimiter.AttemptAcquire(1000)) Check(healthy.IsAcquired, "Cheap liveness remains available");

var captured = new RequestLogs();
var poolMetrics=new DatabasePoolTelemetry(Microsoft.Extensions.Logging.Abstractions.NullLogger<DatabasePoolTelemetry>.Instance);
Check(poolMetrics.Snapshot().Used is null,"Unobserved pool pressure is not fabricated zero");
KeyValuePair<string,object?>[] activityTags=[new("db.client.connection.pool.name","conflumix-api"),new("server.address","never-retained")];
poolMetrics.ObserveActivity("Npgsql","db.client.operation.duration",0.2,activityTags);
poolMetrics.ObserveActivity("Npgsql","db.client.operation.duration",0.3,activityTags);
poolMetrics.ObserveActivity("Npgsql","db.client.operation.duration",9,[new("db.client.connection.pool.name","foreign")]);
poolMetrics.ObserveActivity("Npgsql","db.client.operation.duration",double.NaN,activityTags);
Check(poolMetrics.ActivitySnapshot() is {QueryCount:2,QueryTotalSeconds:0.5,QueryMaximumSeconds:0.3},"Command timing aggregates only the fixed approved pool; no SQL or endpoint tags");
poolMetrics.ObserveActivity("Conflumix.Database","conflumix.database.acquire.duration",0.1,[]);
poolMetrics.ObserveActivity("Npgsql","db.client.connection.npgsql.timeouts",1,activityTags);
poolMetrics.ObserveActivity("Npgsql","db.client.connection.npgsql.pending_requests",1,activityTags);
poolMetrics.ObserveActivity("Npgsql","db.client.connection.npgsql.pending_requests",-1,activityTags);
Check(poolMetrics.ActivitySnapshot() is {AcquisitionCount:1,PoolTimeouts:1,PendingRequests:0},"Queue state and exhaustion remain distinct from query duration");
poolMetrics.ObserveActivity("Conflumix.Database","conflumix.database.lease.active",1,[new("source.operation","Fixture.Read")]);
Check(poolMetrics.ActiveLeaseSources().GetValueOrDefault("Fixture.Read")==1,"Active connection lease is attributed to a fixed source method");
poolMetrics.ObserveActivity("Conflumix.Database","conflumix.database.lease.active",1,[new("source.operation","private/path?token=never")]);
Check(poolMetrics.ActiveLeaseSources().Count==1,"Paths and caller data cannot enter lease-source diagnostics");
poolMetrics.ObserveActivity("Conflumix.Database","conflumix.database.lease.active",-1,[new("source.operation","Fixture.Read")]);
Check(poolMetrics.ActiveLeaseSources().Count==0,"Returned source lease no longer appears active");
KeyValuePair<string,object?>[] poolTags=[new("db.client.connection.pool.name","conflumix-api"),new("db.client.connection.state","used")];
poolMetrics.Observe("db.client.connection.count",2,poolTags);Check(poolMetrics.Snapshot().Used==2,"Installed Npgsql used-connection observation");
poolMetrics.Observe("db.client.connection.max",4,poolTags);Check(poolMetrics.Snapshot().Maximum==4,"Maximum-four pool observation");
poolMetrics.Observe("db.client.connection.count",9,[new("db.client.connection.pool.name","unapproved")]);Check(poolMetrics.Snapshot().Used==2,"Unrelated pool metrics excluded");
poolMetrics.Observe("db.client.connection.count",-1,poolTags);Check(poolMetrics.Snapshot().Used==2,"Invalid pool observation excluded");
using(var actualMetrics=new System.Diagnostics.Metrics.MeterListener()) {
    actualMetrics.InstrumentPublished=(instrument,target)=>{if(instrument.Meter.Name=="Npgsql"&&instrument.Name is "db.client.connection.count" or "db.client.connection.max")target.EnableMeasurementEvents(instrument);};
    actualMetrics.SetMeasurementEventCallback<int>((instrument,value,tags,_)=>poolMetrics.Observe(instrument.Name,value,tags));
    actualMetrics.Start();
    await using var emptySource=new Npgsql.NpgsqlDataSourceBuilder("Host=fixture.invalid;Username=fixture;Maximum Pool Size=4") {Name="conflumix-api"}.Build();
    actualMetrics.RecordObservableInstruments();
    Check(poolMetrics.Snapshot() is {Used:0,Idle:0,Maximum:4},"Actual installed Npgsql observable schema captured without opening any connection");
}
var publicJson=Context(path:"/api/tasks/categories"); publicJson.Request.Method="GET";
Check(PublicResponseCompression.Eligible(publicJson),"Anonymous reference JSON is eligible for compression");
publicJson.Request.Headers.Cookie="session=fixture";
Check(!PublicResponseCompression.Eligible(publicJson),"Cookie responses are excluded from compression");
publicJson.Request.Headers.Clear();publicJson.Request.Headers.Authorization="Bearer fixture";
Check(!PublicResponseCompression.Eligible(publicJson),"Bearer responses are excluded from compression");
Check(!PublicResponseCompression.Eligible(Context(path:"/api/account/profile")),"Private routes are excluded from compression");
var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing", Args = [] });
var observedRoutes = new HashSet<string>();
var observedKeys = new HashSet<string>();
long observedRequests = 0;
var unitMeasurements = true;
using var requestMetrics = new System.Diagnostics.Metrics.MeterListener();
requestMetrics.InstrumentPublished = (instrument, listener) => {
    if (instrument.Meter.Name == "Conflumix.Api" && instrument.Name == "conflumix.http.requests") listener.EnableMeasurementEvents(instrument);
};
requestMetrics.SetMeasurementEventCallback<long>((_, value, tags, _) => {
    lock (observedRoutes) {
        observedRequests += value; unitMeasurements &= value == 1;
        foreach (var tag in tags) {
            observedKeys.Add(tag.Key);
            if (tag.Key == "http.route" && tag.Value is string route) observedRoutes.Add(route);
        }
    }
});
requestMetrics.Start();
builder.Logging.ClearProviders(); builder.Logging.AddProvider(captured);
PublicResponseCompression.Configure(builder.Services);
builder.Services.AddRateLimiter(options => { AnalyticsRateLimiting.Configure(options); ApiRequestProtection.Configure(options); });
await using var app = builder.Build();
app.Urls.Add("http://127.0.0.1:0");
app.UseRouting(); app.UseApiRequestProtection();
app.Use(async (context, next) => {
    if (context.Request.Headers.ContainsKey("X-Fixture-Identity"))
        context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "test-only")], "fixture"));
    await next(context);
});
app.UseRateLimiter();
app.UseWhen(PublicResponseCompression.Eligible, branch=>branch.UseResponseCompression());
app.MapGet("/api/tasks/categories",()=>Results.Json(new{label=new string('a',20000)}));
app.MapGet("/probe/{id}", () => Results.Ok(new { ready = true }));
app.MapGet("/health", () => Results.Ok(new { ready = true }));
await app.StartAsync();
try
{
    using var http = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
    using(var compress=new HttpRequestMessage(HttpMethod.Get,"/api/tasks/categories")) {
        compress.Headers.Add("Accept-Encoding","gzip");using var compressed=await http.SendAsync(compress);
        var bytes=await compressed.Content.ReadAsByteArrayAsync();
        Check(compressed.Content.Headers.ContentEncoding.Contains("gzip")&&bytes.Length<1000,"Actual public JSON is compressed over HTTP");
        using var zipped=new System.IO.Compression.GZipStream(new MemoryStream(bytes),System.IO.Compression.CompressionMode.Decompress);
        using var text=new StreamReader(zipped);Check((await text.ReadToEndAsync()).Contains(new string('a',20000)),"Compression preserves exact JSON content");
    }
    using(var privateRequest=new HttpRequestMessage(HttpMethod.Get,"/api/tasks/categories")) {
        privateRequest.Headers.Add("Accept-Encoding","gzip");privateRequest.Headers.Add("Cookie","session=fixture");
        using var privateResponse=await http.SendAsync(privateRequest);
        Check(!privateResponse.Content.Headers.ContentEncoding.Any(),"Actual cookie request remains uncompressed");
    }
    using var request = new HttpRequestMessage(HttpMethod.Get, "/probe/private-identifier?value=do-not-log-this");
    request.Headers.Add("X-Fixture-Identity", "true");
    using var response = await http.SendAsync(request);
    Check(response.IsSuccessStatusCode, "Protected response middleware executes over actual HTTP");
    Check(response.Headers.GetValues("X-Content-Type-Options").Single() == "nosniff", "API nosniff header");
    Check(response.Headers.GetValues("X-Frame-Options").Single() == "DENY", "API framing denied");
    Check(response.Headers.CacheControl?.Private == true && response.Headers.CacheControl.NoStore, "Authenticated responses cannot enter shared caches");
    using var missing = await http.GetAsync("/missing");
    Check(missing.StatusCode == HttpStatusCode.NotFound && missing.Headers.Contains("X-Content-Type-Options"), "Failure responses retain baseline headers");
    var correlation = missing.Headers.GetValues("X-Conflumix-Request-Id").Single();
    Check(correlation.Length == 32 && correlation.All(Uri.IsHexDigit), "Request reference is server-derived bounded hexadecimal");
    Check(captured.Messages.Any(m => m.Contains("/probe/{id}")), "Telemetry records route templates");
    Check(captured.Messages.Any(m => m.Contains("+00:00")), "Telemetry includes UTC event time");
    Check(captured.Messages.All(m => !m.Contains("private-identifier") && !m.Contains("do-not-log-this")), "Telemetry excludes concrete identifiers and query content");
    // Local fixture only: no hosted database/provider traffic or business writes.
    for (var i = 1; i < 240; i++)
    {
        using var normal = new HttpRequestMessage(HttpMethod.Get, "/probe/fixture");
        normal.Headers.Add("X-Fixture-Identity", "true");
        using var normalResponse = await http.SendAsync(normal);
        if (!normalResponse.IsSuccessStatusCode) throw new Exception("Premature baseline rejection");
    }
    using var excess = new HttpRequestMessage(HttpMethod.Get, "/probe/fixture");
    excess.Headers.Add("X-Fixture-Identity", "true");
    using var limited = await http.SendAsync(excess);
    Check(limited.StatusCode == HttpStatusCode.TooManyRequests, "Actual HTTP excess returns 429");
    Check(limited.Headers.RetryAfter is not null, "Actual HTTP excess includes retry guidance");
    using var healthResponse = await http.GetAsync("/health");
    Check(healthResponse.IsSuccessStatusCode, "Actual liveness remains available after account exhaustion");
    lock (observedRoutes) {
        Check(observedRequests >= 240 && unitMeasurements, "Actual HTTP requests contribute one counter observation each");
        Check(observedKeys.SetEquals(["http.route", "http.request.method", "http.response.status_code"]), "Metric labels contain no identity, reference, URL or other uncontrolled dimension");
        Check(observedRoutes.Count <= 4 && observedRoutes.All(route => route is "/health" or "/probe/{id}" or "/api/tasks/categories" or "unmatched"), "Concrete paths collapse to the finite route-template set");
    }
}
finally { await app.StopAsync(); }
Console.WriteLine($"PASS: {checks} request protection, isolation, actual HTTP header and safe telemetry assertions.");

sealed class RequestLogs : ILoggerProvider
{
    public List<string> Messages { get; } = [];
    public ILogger CreateLogger(string categoryName) => new Sink(categoryName, Messages);
    public void Dispose() { }
    private sealed class Sink(string category, List<string> messages) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel level) => category == "Conflumix.Api.Requests";
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? exception, Func<TState, Exception?, string> format)
        { if (IsEnabled(level)) messages.Add(format(state, exception)); }
    }
}
