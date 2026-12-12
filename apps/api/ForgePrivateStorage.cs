using System.Net;
using System.Net.Http.Headers;

namespace Conflumix.Api;

/// <summary>Private object delivery after the workroom endpoint has authorized its participant.</summary>
public static class ForgePrivateStorage
{
    public static bool ValidObjectPath(string path)
    {
        // FORGE uploads deliberately use UUID/UUID with no extension; seller image rules differ.
        return path.Length == 73 && path[36] == '/'
            && Guid.TryParseExact(path[..36], "D", out _) && Guid.TryParseExact(path[37..], "D", out _);
    }

    public static HttpRequestMessage? CreateRequest(IConfiguration config, HttpMethod method, string path, string? bearer = null, string bucket = "forge-task-attachments")
    {
        if (!Uri.TryCreate(config["Supabase:Url"], UriKind.Absolute, out var uri) || uri.Scheme != "https"
            || !ValidObjectPath(path) || bucket is not ("forge-task-attachments" or "forge-profile-media")) return null;
        var key = bearer is null ? config["Supabase:SecretKey"] : config["Supabase:PublishableKey"];
        if (string.IsNullOrWhiteSpace(key)) return null;
        var request = new HttpRequestMessage(method, $"{uri.ToString().TrimEnd('/')}/storage/v1/object/{bucket}/{path}");
        request.Headers.Add("apikey", key);
        // Modern secret keys are API keys, not JWTs. Legacy service-role JWTs support both headers.
        if (bearer is not null) request.Headers.Authorization = AuthenticationHeaderValue.Parse(bearer);
        else if (!key.StartsWith("sb_secret_", StringComparison.Ordinal)) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        return request;
    }

    public static async Task<IResult> DownloadAsync(HttpClient client, HttpRequestMessage request, string mime, string name, HttpContext context, CancellationToken ct)
    {
        try
        {
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return Results.Problem(statusCode: 404, title: "This attachment is no longer available.");
            if (!response.IsSuccessStatusCode)
                return Results.Problem(statusCode: 503, title: "Private file delivery is unavailable. Please retry or contact the project administrator.");
            if (response.Content.Headers.ContentLength is > 5242880)
                return Results.Problem(statusCode: 503, title: "The stored attachment exceeds the supported file size.");
            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var buffer = new MemoryStream();
            var chunk = new byte[8192];
            int read;
            while ((read = await stream.ReadAsync(chunk, ct)) > 0)
            {
                if (buffer.Length + read > 5242880)
                    return Results.Problem(statusCode: 503, title: "The stored attachment exceeds the supported file size.");
                await buffer.WriteAsync(chunk.AsMemory(0, read), ct);
            }
            if (buffer.Length == 0) return Results.Problem(statusCode: 404, title: "This attachment has no downloadable content.");
            context.Response.Headers.CacheControl = "private, no-store";
            context.Response.Headers.XContentTypeOptions = "nosniff";
            return Results.File(buffer.ToArray(), mime, name);
        }
        catch (HttpRequestException)
        {
            return Results.Problem(statusCode: 503, title: "Private file storage could not be reached. Please retry.");
        }
        catch (IOException)
        {
            return Results.Problem(statusCode: 503, title: "The file transfer was interrupted. Please retry.");
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return Results.Problem(statusCode: 503, title: "Private file storage timed out. Please retry.");
        }
    }
}
