using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;

namespace Conflumix.Api;

/// <summary>Explicit local command mode; never exposes an HTTP diagnostic endpoint.</summary>
internal static class EndpointAudit
{
    public static void Export(WebApplication app, string path)
    {
        if (!app.Environment.IsDevelopment())
            throw new InvalidOperationException("Endpoint audit export requires Development.");
        var endpoints = ((IEndpointRouteBuilder)app).DataSources.SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>().Select(endpoint => new
            {
                route = endpoint.RoutePattern.RawText,
                methods = endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? [],
                authorization = endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null ? "explicit-anonymous"
                    : endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Count > 0 ? "required" : "public",
                policies = endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Select(value => value.Policy).Where(value => value is not null).ToArray(),
                roles = endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Select(value => value.Roles).Where(value => value is not null).ToArray(),
                ratePolicy = endpoint.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName,
                globalRateLimit = endpoint.Metadata.GetMetadata<DisableRateLimitingAttribute>() is null,
                handler = endpoint.Metadata.GetMetadata<System.Reflection.MethodInfo>() is { } method
                    ? $"{method.DeclaringType?.FullName}.{method.Name}" : null,
                acceptedTypes = endpoint.Metadata.GetMetadata<IAcceptsMetadata>()?.ContentTypes,
                bodyLimitBytes = endpoint.Metadata.GetMetadata<IRequestSizeLimitMetadata>()?.MaxRequestBodySize ?? 8*1024*1024,
                jsonMaximumDepth = 32,
                bodyContract = Contract(endpoint.Metadata.GetMetadata<IAcceptsMetadata>()?.RequestType),
                declaredParameters = endpoint.Metadata.GetMetadata<System.Reflection.MethodInfo>()?.GetParameters()
                    .Select(parameter=>new {name=parameter.Name,type=parameter.ParameterType.Name}).ToArray(),
            }).OrderBy(endpoint => endpoint.route).ThenBy(endpoint => string.Join(",", endpoint.methods)).ToArray();
        File.WriteAllText(Path.GetFullPath(path), JsonSerializer.Serialize(new
        {
            utc = DateTimeOffset.UtcNow, mode = "metadata-only; host/workers not started; no database connection opened",
            count = endpoints.Length, endpoints,
        }, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static object? Contract(Type? type)
    {
        if(type is null)return null;
        return new {name=type.FullName,fields=type.GetProperties(System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Instance)
            .Take(100).Select(property=>new {name=JsonNamingPolicy.CamelCase.ConvertName(property.Name),type=property.PropertyType.Name,
                declaredAttributes=property.CustomAttributes.Select(attribute=>attribute.AttributeType.Name).ToArray()}).ToArray(),
            qualification="Declared shape only; handler/custom range, ownership and lifecycle validators still require source/fixture evidence."};
    }
}
