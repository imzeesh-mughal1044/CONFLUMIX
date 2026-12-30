using System.IO.Compression;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.ResponseCompression;

namespace Conflumix.Api;

public static class PublicResponseCompression
{
    private static readonly HashSet<string> PublicJson = new(StringComparer.Ordinal) {
        "/api/trove/discovery", "/api/trove/discovery/categories", "/api/trove/discovery/attributes",
        "/api/reuse/discovery", "/api/reuse/discovery/categories", "/api/reuse/discovery/attributes",
        "/api/tasks/categories", "/api/tasks/skills", "/api/tasks/discovery", "/api/tasks/discovery/references",
        "/api/haven/needs", "/api/haven/needs/options", "/api/haven/resources",
    };
    public static bool Eligible(HttpContext context) => HttpMethods.IsGet(context.Request.Method)
        && !context.Request.Headers.ContainsKey("Authorization") && !context.Request.Headers.ContainsKey("Cookie")
        && context.User.Identity?.IsAuthenticated != true
        && context.GetEndpoint()?.Metadata.GetOrderedMetadata<IAuthorizeData>().Count is not > 0
        && (PublicJson.Contains(context.Request.Path.Value ?? "") || context.Request.Path.StartsWithSegments("/api/v1/locations"));

    public static void Configure(IServiceCollection services)
    {
        services.AddResponseCompression(options => {
            options.EnableForHttps = true;
            options.MimeTypes = ["application/json"];
            options.Providers.Add<BrotliCompressionProvider>(); options.Providers.Add<GzipCompressionProvider>();
        });
        services.Configure<BrotliCompressionProviderOptions>(options => options.Level = CompressionLevel.Fastest);
        services.Configure<GzipCompressionProviderOptions>(options => options.Level = CompressionLevel.Fastest);
    }
}
