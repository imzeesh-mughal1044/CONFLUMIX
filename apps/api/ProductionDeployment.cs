using Microsoft.Extensions.DependencyInjection;

namespace Conflumix.Api;

public static class ProductionDeployment
{
    public const string AnalyticsClient = "conflumix-analytics";

    public static void ConfigureAnalytics(IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddTransient<AnalyticsContextHandler>();
        services.AddHttpClient(AnalyticsClient, client =>
        {
            var key = configuration["Analytics:ApiKey"];
            if (!string.IsNullOrWhiteSpace(key)) client.DefaultRequestHeaders.Add("X-Conflumix-Analytics-Key", key);
        }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false })
          .AddHttpMessageHandler<AnalyticsContextHandler>();
    }

    public static void Validate(IConfiguration configuration, IHostEnvironment environment)
    {
        if (environment.IsDevelopment()) return;
        RequireHttps(configuration["Analytics:BaseUrl"], "Analytics:BaseUrl");
        RequireHttps(configuration["Supabase:Url"], "Supabase:Url");
        RequireHttps(configuration["Safepay:ReturnBaseUrl"], "Safepay:ReturnBaseUrl");
        if (string.IsNullOrWhiteSpace(configuration["Analytics:ApiKey"]) || configuration["Analytics:ApiKey"]!.Length < 32)
            throw new InvalidOperationException("Analytics:ApiKey must contain at least 32 characters outside Development.");
        var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        if (origins.Length == 0) throw new InvalidOperationException("Configure exact HTTPS Cors:AllowedOrigins.");
        foreach (var origin in origins)
        {
            var uri = RequireHttps(origin, "Cors:AllowedOrigins");
            if (uri.GetLeftPart(UriPartial.Authority) != origin)
                throw new InvalidOperationException("CORS origins must contain only the HTTPS origin, without path, wildcard or trailing slash.");
        }
        if (configuration.GetValue<bool>("SharedLifecycle:EnableTransitions"))
            throw new InvalidOperationException("Lifecycle transitions must remain disabled for this demonstration.");
        var connection = configuration.GetConnectionString("Conflumix");
        if (string.IsNullOrWhiteSpace(connection)) throw new InvalidOperationException("Configure the existing restricted database connection.");
        var database = new Npgsql.NpgsqlConnectionStringBuilder(connection);
        if (database.SslMode is not (Npgsql.SslMode.Require or Npgsql.SslMode.VerifyCA or Npgsql.SslMode.VerifyFull)
            || database.Username is "postgres" or "service_role")
            throw new InvalidOperationException("The deployment requires TLS and the existing restricted database login.");
        if (configuration.GetValue<bool>("Database:UseTransactionPool") || database.Port != 5432
            || database.NoResetOnClose || database.MinPoolSize != 0 || database.Multiplexing || database.MaxAutoPrepare != 0
            || configuration.GetValue("Database:MaxPoolSize", 4) is < 1 or > 4)
            throw new InvalidOperationException("Preserve session port 5432, reset on close, minimum pool zero, maximum budget four, and disabled multiplexing/preparation.");
    }

    private static Uri RequireHttps(string? value, string setting)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps
            || uri.IsLoopback || uri.Host.Contains('*') || !string.IsNullOrEmpty(uri.UserInfo)
            || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
            throw new InvalidOperationException($"{setting} must be an explicit non-loopback HTTPS URL.");
        return uri;
    }
}
