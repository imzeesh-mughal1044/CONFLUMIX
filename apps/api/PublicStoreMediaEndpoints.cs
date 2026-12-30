using System.Net.Http.Headers;
using Npgsql;

namespace Conflumix.Api;

public static class PublicStoreMediaEndpoints
{
    public static void MapPublicStoreMediaEndpoints(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/stores/{id:guid}/logo",Logo).RequireRateLimiting("seller");

    private static async Task<IResult> Logo(Guid id,ConflumixDatabase db,IConfiguration config,IHttpClientFactory clients,HttpContext context,CancellationToken ct)
    {
        if(db.DataSource is null)return Results.StatusCode(503);
        string path,mime;
        await using (var connection=await db.DataSource.OpenObservedConnectionAsync(ct)) {
        await using var command=new NpgsqlCommand("""
            SELECT a.object_path,a.mime_type FROM app.store s
            JOIN app.seller_profile p ON p.id=s.seller_profile_id
            JOIN app.app_user u ON u.id=p.user_id AND u.status='active'
            JOIN app.seller_participation participation ON participation.seller_profile_id=p.id
              AND participation.mode=s.mode AND participation.status='active'
            JOIN app.uploaded_asset a ON a.id=s.logo_asset_id AND a.owner_user_id=p.user_id
              AND a.purpose='store_logo' AND a.bucket='seller-shop-media' AND a.deleted_at IS NULL
            WHERE s.id=@id AND s.status='active' AND s.mode IN ('trove','reuse')
            """,connection);
        command.Parameters.AddWithValue("id",id);
        await using(var reader=await command.ExecuteReaderAsync(ct))
        {
            if(!await reader.ReadAsync(ct))return Results.NotFound();
            path=reader.GetString(0);mime=reader.GetString(1);
        }
        }
        if(!SellerDocumentVerifier.ValidObjectPath(path)||mime is not ("image/jpeg" or "image/png" or "image/webp"))return Results.NotFound();
        var key=config.GetSection(SupabaseOptions.SectionName).Get<SupabaseOptions>()?.SecretKey;
        if(string.IsNullOrWhiteSpace(key)||!Uri.TryCreate(config["Supabase:Url"],UriKind.Absolute,out var project)||project.Scheme!="https")return Results.StatusCode(503);
        using var request=new HttpRequestMessage(HttpMethod.Get,$"{project.AbsoluteUri.TrimEnd('/')}/storage/v1/object/seller-shop-media/{path}");
        request.Headers.Add("apikey",key);request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",key);
        using var response=await clients.CreateClient().SendAsync(request,HttpCompletionOption.ResponseHeadersRead,ct);
        if(!response.IsSuccessStatusCode)return Results.NotFound();
        if(response.Content.Headers.ContentLength>5242880)return Results.NotFound();
        var bytes=await response.Content.ReadAsByteArrayAsync(ct);
        if(bytes.Length is <1 or >5242880)return Results.NotFound();
        context.Response.Headers.XContentTypeOptions="nosniff";
        context.Response.Headers.CacheControl="public,max-age=60";
        return Results.File(bytes,mime);
    }
}
