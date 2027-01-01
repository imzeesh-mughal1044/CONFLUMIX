// Isolated API/contract acceptance. No hosted DB, credentials, accounts or writes.
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using Conflumix.Api;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using static Conflumix.Api.MarketplaceIntelligenceEndpoints;

var checks = 0;
void Check(bool condition, string label) { if (!condition) throw new Exception(label); checks++; }
var now = DateTimeOffset.UtcNow;
var valid = new EngagementEvent(Guid.NewGuid(), "product", Guid.NewGuid(), "impression", "search", now, null);
Check(Valid(valid, now), "Valid impression");
foreach (var kind in EntityTypes) { Check(Valid(valid with { EntityType = kind }, now), "Entity mapping"); Check(Marketplace(kind).Length > 0, "Marketplace mapping"); }
foreach (var source in Sources.Where(s => s != "direct")) Check(Valid(valid with { Source = source }, now), "Source");
foreach (var invalid in new[] { valid with { Id = Guid.Empty }, valid with { EntityId = Guid.Empty },
    valid with { Type = "completion" }, valid with { EntityType = "unknown" }, valid with { Source = "https://sensitive.example" },
    valid with { OccurredAt = now.AddMinutes(-6) }, valid with { OccurredAt = now.AddMinutes(1) },
    valid with { Source = "direct" }, valid with { ImpressionId = Guid.NewGuid() } }) Check(!Valid(invalid, now), "Rejected forged event");
Check(Valid(valid with { Type = "listing_click", ImpressionId = Guid.NewGuid() }, now), "Click association candidate");
try { JsonSerializer.Deserialize<EngagementBatch>("{\"browserId\":null,\"events\":[],\"userId\":\"forged\"}", JsonSerializerOptions.Web); throw new Exception("Accepted client identity"); }
catch (JsonException) { checks++; }

var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing", Args = [] });
builder.Logging.ClearProviders(); builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["Intelligence:EngagementEnabled"] = "false" });
builder.Services.AddSingleton(new ProfileStore(null));
var dbType = typeof(ProfileStore).Assembly.GetType("ConflumixDatabase")!;
builder.Services.AddSingleton(dbType, Activator.CreateInstance(dbType, [null])!);
builder.Services.AddHttpClient();
builder.Services.AddAuthentication("isolated").AddScheme<AuthenticationSchemeOptions, IsolatedIdentity>("isolated", _ => {});
builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(options => {
    options.RejectionStatusCode = 429;
    foreach (var name in new[] { "engagement", "seller" }) options.AddPolicy(name, _ =>
        System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter("test", _ => new() { PermitLimit = 100, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});
await using var app = builder.Build();
app.UseAuthentication();app.UseAuthorization();app.UseRateLimiter();app.MapMarketplaceIntelligenceEndpoints();
await app.StartAsync();
try {
    using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
    Check((await client.GetAsync("/api/intelligence/engagement/config")).StatusCode == HttpStatusCode.OK, "Config readable");
    Check((await client.GetAsync($"/api/intelligence/entities/product/{valid.EntityId}")).StatusCode == HttpStatusCode.Unauthorized, "Anonymous analytics denied");
    async Task<HttpStatusCode> Post(object payload) => (await client.PostAsJsonAsync("/api/intelligence/engagement/events", payload)).StatusCode;
    Check(await Post(new { browserId = Guid.NewGuid(), events = new[] { valid } }) == HttpStatusCode.ServiceUnavailable, "Disabled persistence fails unavailable");
    Check(await Post(new { browserId = Guid.NewGuid(), events = Array.Empty<EngagementEvent>() }) == HttpStatusCode.BadRequest, "Empty batch rejected");
    Check(await Post(new { browserId = Guid.NewGuid(), events = Enumerable.Repeat(valid,25).ToArray() }) == HttpStatusCode.BadRequest, "Oversized batch rejected");
    Check(await Post(new { browserId = Guid.NewGuid(), events = new[] { valid with { Type="purchase" } } }) == HttpStatusCode.BadRequest, "Fake purchase rejected");
    Check(await Post(new { browserId = Guid.NewGuid(), events = new[] { valid }, userId = Guid.NewGuid() }) == HttpStatusCode.BadRequest, "Arbitrary client identity rejected");
    Check(await Post(new { browserId = Guid.NewGuid(), events = new[] { valid with { EntityType="organization" } } }) == HttpStatusCode.BadRequest, "Invalid entity rejected");
    client.DefaultRequestHeaders.Authorization = new("Bearer","invalid");
    Check(await Post(new { browserId = Guid.NewGuid(), events = new[] { valid } }) == HttpStatusCode.Unauthorized, "Invalid bearer cannot downgrade to anonymous");
    client.DefaultRequestHeaders.Authorization = null;
    client.DefaultRequestHeaders.Add("X-Isolated-Identity","test");
    Check((await client.GetAsync($"/api/intelligence/entities/product/{valid.EntityId}")).StatusCode == HttpStatusCode.ServiceUnavailable, "Authorized disabled analysis is unavailable, not zero");
    Console.WriteLine($"PASS: {checks} isolated policy/HTTP assertions. No database or real identities used.");
} finally { await app.StopAsync(); }

sealed class IsolatedIdentity(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync() => Task.FromResult(
        Request.Headers.ContainsKey("X-Isolated-Identity") ? AuthenticateResult.Success(new AuthenticationTicket(
            new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "test-only")], Scheme.Name)), Scheme.Name)) : AuthenticateResult.NoResult());
}
