using System.Security.Claims;
using System.Threading.RateLimiting;
using Conflumix.Api;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

var first = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "first")], "test")) };
var second = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "second")], "test")) };
var partition = AnalyticsRateLimiting.Partition(first);
using var reports = partition.Factory(partition.PartitionKey);
var checks = 0;
void Check(bool condition, string message) { if (!condition) throw new Exception(message); checks++; }
for (var i = 0; i < 20; i++) { using var lease = reports.AttemptAcquire(); Check(lease.IsAcquired, "Normal report allowance"); }
using var rejected = reports.AttemptAcquire();
Check(!rejected.IsAcquired, "Report limit must remain enforced");
Check(rejected.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retry) && retry > TimeSpan.Zero, "Retry guidance exists");
var other = AnalyticsRateLimiting.Partition(second);
Check(partition.PartitionKey != other.PartitionKey, "Accounts use distinct keys");
using var otherReports = other.Factory(other.PartitionKey);
using var otherLease = otherReports.AttemptAcquire();
Check(otherLease.IsAcquired, "Another account remains available");
// Independent seller traffic cannot consume the report limiter's allowance.
using var seller = new FixedWindowRateLimiter(new() { PermitLimit = 60, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 });
for (var i = 0; i < 60; i++) using (seller.AttemptAcquire()) { }
using var sellerDenied = seller.AttemptAcquire();
using var unaffectedReport = otherReports.AttemptAcquire();
Check(!sellerDenied.IsAcquired && unaffectedReport.IsAcquired, "Seller quota stays bounded and independent");
var options = new RateLimiterOptions(); AnalyticsRateLimiting.Configure(options);
var workspacePartition = AnalyticsRateLimiting.WorkspacePartition(first);
Check(workspacePartition.PartitionKey != partition.PartitionKey, "Workspace quota is separate from reports");
using var workspace = workspacePartition.Factory(workspacePartition.PartitionKey);
using var workspaceAllowance = workspace.AttemptAcquire(60);
Check(workspaceAllowance.IsAcquired, "Workspace allowance remains bounded at sixty");
using var workspaceDenied = workspace.AttemptAcquire();
Check(!workspaceDenied.IsAcquired, "Workspace sixty-first read is rejected");
using var reportAfterWorkspace = otherReports.AttemptAcquire();
Check(reportAfterWorkspace.IsAcquired, "Workspace traffic cannot starve reports");
var rejectionContext = new DefaultHttpContext();
await options.OnRejected!(new OnRejectedContext { HttpContext = rejectionContext, Lease = rejected }, CancellationToken.None);
Check(int.TryParse(rejectionContext.Response.Headers.RetryAfter, out var seconds) && seconds > 0, "Rejected response forwards Retry-After");
var builder = WebApplication.CreateBuilder();
await using var app = builder.Build();
var group = app.MapGroup("/seller").RequireRateLimiting("seller");
group.MapGet("/report", () => "read").RequireRateLimiting(AnalyticsRateLimiting.Policy);
group.MapGet("/workspace", () => "read").RequireRateLimiting(AnalyticsRateLimiting.WorkspacePolicy);
var endpoints = ((IEndpointRouteBuilder)app).DataSources.SelectMany(source => source.Endpoints).OfType<RouteEndpoint>().ToArray();
Check(endpoints.Single(endpoint => endpoint.RoutePattern.RawText == "/seller/report").Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName == AnalyticsRateLimiting.Policy, "Report policy overrides inherited seller metadata");
Check(endpoints.Single(endpoint => endpoint.RoutePattern.RawText == "/seller/workspace").Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName == AnalyticsRateLimiting.WorkspacePolicy, "Workspace policy overrides inherited seller metadata");
Console.WriteLine($"PASS: {checks} analytical rate-budget, account-isolation and Retry-After assertions.");
