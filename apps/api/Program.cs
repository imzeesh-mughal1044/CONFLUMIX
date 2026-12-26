using System.Diagnostics;
using System.Text;
using System.Threading.RateLimiting;
using Conflumix.Api;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.IdentityModel.Tokens;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
ProductionDeployment.Validate(builder.Configuration, builder.Environment);
const string corsPolicy = "conflumix-web";

var supabase = builder.Configuration.GetSection(SupabaseOptions.SectionName).Get<SupabaseOptions>() ?? new SupabaseOptions();
var issuer = string.IsNullOrWhiteSpace(supabase.JwtIssuer)
    ? string.IsNullOrWhiteSpace(supabase.Url) ? null : $"{supabase.Url.TrimEnd('/')}/auth/v1"
    : supabase.JwtIssuer.TrimEnd('/');
var audience = string.IsNullOrWhiteSpace(supabase.JwtAudience) ? "authenticated" : supabase.JwtAudience;

if (string.IsNullOrWhiteSpace(issuer))
{
    throw new InvalidOperationException("Supabase:JwtIssuer or Supabase:Url must be configured.");
}

if (!supabase.UseJwks && string.IsNullOrWhiteSpace(supabase.JwtSecret))
{
    throw new InvalidOperationException("Supabase:JwtSecret is required when Supabase:UseJwks is false.");
}

builder.Services.AddProblemDetails();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = true;
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = issuer,
            ValidateAudience = true,
            ValidAudience = audience,
            ValidateLifetime = true,
            RequireExpirationTime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = "sub",
            RoleClaimType = "role",
        };

        if (supabase.UseJwks)
        {
            options.Authority = issuer;
            options.MetadataAddress = $"{issuer}/.well-known/openid-configuration";
        }
        else
        {
            options.TokenValidationParameters.IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(supabase.JwtSecret!));
            options.TokenValidationParameters.ValidAlgorithms = [SecurityAlgorithms.HmacSha256];
        }
    });
builder.Services.AddAuthorization();
builder.Services.AddHttpClient<SellerDocumentVerifier>();
builder.Services.AddHttpClient<SafepaySandboxClient>(client => client.Timeout = TimeSpan.FromSeconds(8));
builder.Services.AddHostedService<SafepayEventWorker>();
builder.Services.AddHostedService<ReuseReservationExpiryService>();
builder.Services.AddHostedService<HavenMatchingWorker>();
builder.Services.AddHttpClient();
ProductionDeployment.ConfigureAnalytics(builder.Services, builder.Configuration);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("engagement", context => RateLimitPartition.GetFixedWindowLimiter(
        context.User.FindFirst("sub")?.Value ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    options.AddPolicy("forge", context => RateLimitPartition.GetFixedWindowLimiter(
        context.User.FindFirst("sub")?.Value ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    options.AddPolicy("seller", context => RateLimitPartition.GetFixedWindowLimiter(
        context.User.FindFirst("sub")?.Value ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    options.AddPolicy("seller-review", context => RateLimitPartition.GetFixedWindowLimiter(
        context.User.FindFirst("sub")?.Value ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    options.AddPolicy("webhook", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 120, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy(corsPolicy, policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod();
        }
    });
});

builder.Services.AddSingleton<ConflumixDatabase>(provider =>
{
    var connectionString = builder.Configuration.GetConnectionString("Conflumix");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        return new ConflumixDatabase(null);
    }

    try
    {
        var options=DatabaseConnectionPolicy.Options(connectionString,builder.Configuration.GetValue("Database:MaxPoolSize",4),builder.Configuration.GetValue<bool>("Database:UseTransactionPool"));
        return new ConflumixDatabase(new NpgsqlDataSourceBuilder(options.ConnectionString).Build());
    }
    catch (Exception error)
    {
        provider.GetRequiredService<ILoggerFactory>()
            .CreateLogger("Conflumix.Api.Database")
            .LogError(error, "The configured database connection string is invalid.");
        return new ConflumixDatabase(null);
    }
});
builder.Services.AddSingleton(provider =>
    new ProfileStore(provider.GetRequiredService<ConflumixDatabase>().DataSource));

var app = builder.Build();
if (allowedOrigins.Length == 0)
{
    app.Logger.LogWarning("No browser origins are configured; CORS will block browser API calls.");
}

app.Use(async (context, next) =>
{
    await next(context);
    if (context.Request.Path.StartsWithSegments("/api/seller/trove/products"))
    {
        app.Logger.LogInformation(
            "TROVE product request {Reference}: {Method} {Path} returned {StatusCode}.",
            Activity.Current?.Id ?? context.TraceIdentifier,
            context.Request.Method,
            context.Request.Path,
            context.Response.StatusCode);
    }
});
app.UseExceptionHandler(exceptionApp =>
{
    exceptionApp.Run(async context =>
    {
        var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        var reference = Activity.Current?.Id ?? context.TraceIdentifier;
        var logger = context.RequestServices.GetRequiredService<ILoggerFactory>()
            .CreateLogger("Conflumix.Api.UnhandledException");
        if(context.RequestAborted.IsCancellationRequested)
        {
            logger.LogDebug("Client cancelled {Method} {Path}, reference {Reference}.",context.Request.Method,context.Request.Path,reference);
            context.Response.StatusCode=499;
            return;
        }
        if (exception is BadHttpRequestException badRequest)
        {
            logger.LogWarning(exception,
                "Invalid API request {Reference} for {Method} {Path}.",
                reference, context.Request.Method, context.Request.Path);
            await Results.Json(new
            {
                error = "The request contains invalid or malformed information.",
                reference,
            }, statusCode: badRequest.StatusCode).ExecuteAsync(context);
            return;
        }

        if (exception is PostgresException { SqlState: "P2006" })
        {
            logger.LogWarning("A promotion invariant rejected {Method} {Path}, reference {Reference}.",
                context.Request.Method, context.Request.Path, reference);
            await Results.Json(new
            {
                error = "This product change conflicts with an enabled promotion. Review or deactivate the promotion, then try again.",
                reference,
            }, statusCode: StatusCodes.Status409Conflict).ExecuteAsync(context);
            return;
        }

        if (DatabaseConnectionPolicy.CapacityFailure(exception)||DatabaseConnectionPolicy.TransportFailure(exception))
        {
            logger.LogWarning("Transient database transport failure for {Method} {Path}, reference {Reference}.",
                context.Request.Method, context.Request.Path, reference);
            context.Response.Headers.RetryAfter="5";
            await Results.Json(new
            {
                error = "The database connection is temporarily unavailable. Please retry shortly.",
                reference,
            }, statusCode: StatusCodes.Status503ServiceUnavailable).ExecuteAsync(context);
            return;
        }

        logger.LogError(exception,
            "Unhandled API exception {Reference} for {Method} {Path}.",
            reference, context.Request.Method, context.Request.Path);

        await Results.Json(new
        {
            error = "An unexpected server error prevented the request from completing.",
            reference,
        }, statusCode: StatusCodes.Status500InternalServerError).ExecuteAsync(context);
    });
});
app.UseCors(corsPolicy);
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapGet("/", () => Results.Ok(new
{
    service = "CONFLUMIX API",
    status = "ok",
    authentication = "Supabase JWT validation",
    endpoints = new[] { "/api/auth/me", "/health", "/health/db" },
}));
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapDatabaseHealth();
app.MapAuthEndpoints();
app.MapHavenOrganizationEndpoints();
app.MapHavenNeedEndpoints();
app.MapHavenResourceEndpoints();
app.MapHavenContributionEndpoints();
app.MapHavenTroveEndpoints();
app.MapHavenRelayEndpoints();
app.MapHavenForgeEndpoints();
app.MapHavenFulfillmentEndpoints();
app.MapHavenMatchingEndpoints();
app.MapHavenIntelligenceEndpoints();
app.MapLocationEndpoints();
app.MapSellerShopEndpoints();
app.MapSellerOnboardingEndpoints();
app.MapSellerCategoryEndpoints();
app.MapReuseListingEndpoints();
app.MapReuseOfferEndpoints();
app.MapReuseCartEndpoints();
app.MapReuseReservationEndpoints();
app.MapReuseCheckoutEndpoints();
app.MapReuseOrderEndpoints();
app.MapReuseShipmentEndpoints();
app.MapReuseHandoverEndpoints();
app.MapReuseReturnEndpoints();
app.MapReuseReviewEndpoints();
app.MapReusePublicListingEndpoints();
app.MapReuseEngagementEndpoints();
app.MapMarketplaceIntelligenceEndpoints();
app.MapReuseDiscoveryEndpoints();
app.MapReuseBenchmarkEndpoints();
app.MapReuseSavedEndpoints();
app.MapTroveProductEndpoints();
app.MapTrovePromotionEndpoints();
app.MapTroveTransferEndpoints();
app.MapTrovePublicProductEndpoints();
app.MapTroveDiscoveryEndpoints();
app.MapUnifiedDiscoveryEndpoints();
app.MapPublicModeInsightsEndpoints();
app.MapPublicStoreMediaEndpoints();
app.MapOwnedItemEndpoints();
app.MapSellerReviewEndpoints();
app.MapTroveAnalyticsEndpoints();
app.MapTroveSellerInsightsEndpoints();
app.MapTroveCommercialIntelligenceEndpoints();
app.MapSafepayWebhookEndpoints();
app.MapTroveCartEndpoints();
app.MapTroveCheckoutEndpoints();
app.MapTroveOrderEndpoints();
app.MapTroveOrderOperationsEndpoints();
app.MapNotificationEndpoints();
app.MapAddressEndpoints();
app.MapAccountProfileEndpoints();
app.MapAccountAddressManagement();
app.MapAccountHistoryEndpoints();
app.MapTroveSavedEndpoints();
app.MapTroveShippingEndpoints();
app.MapReuseShippingEndpoints();
app.MapTroveShipmentEndpoints();
app.MapTroveReviewEndpoints();
app.MapTroveReturnEndpoints();
app.MapTaskEndpoints();
app.MapForgeProfileEndpoints();
app.MapTaskAttachmentEndpoints();
app.MapTaskPublisherEndpoints();
app.MapTaskDiscoveryEndpoints();
app.MapTaskProposalEndpoints();
app.MapTaskExecutionEndpoints();
app.MapForgePaymentEndpoints();
app.MapTaskAnalyticsEndpoints();
app.MapForgeIntelligenceEndpoints();

app.Run();

internal sealed class ConflumixDatabase(NpgsqlDataSource? dataSource)
{
    public NpgsqlDataSource? DataSource { get; } = dataSource;
}
