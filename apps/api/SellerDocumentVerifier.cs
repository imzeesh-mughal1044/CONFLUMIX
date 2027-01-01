using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;

namespace Conflumix.Api;

public sealed record VerifiedSellerDocument(string ObjectPath, string MimeType, long ByteSize);

// Uses the caller's validated JWT and the publishable project key. No service key is used.
public sealed class SellerDocumentVerifier(HttpClient http, IConfiguration configuration, IUploadMalwareScanner? scanner = null)
{
    private const long MaximumBytes = 5 * 1024 * 1024;
    private static readonly Regex ObjectPathPattern = new(
        @"\A(?<owner>[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})/(?<object>[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})\.(?<extension>jpg|jpeg|png|webp)\z",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex ProductMediaPathPattern = new(
        @"\A(?<owner>[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})/(?<object>[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})\.(?<extension>jpg|jpeg|png|webp|mp4)\z",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static bool ValidObjectPath(string path) => ObjectPathPattern.IsMatch(path);
    public static bool ValidProductMediaPath(string path) => ProductMediaPathPattern.IsMatch(path);

    public bool IsConfigured =>
        Uri.TryCreate(configuration["Supabase:Url"], UriKind.Absolute, out var uri) &&
        uri.Scheme == Uri.UriSchemeHttps &&
        !string.IsNullOrWhiteSpace(configuration["Supabase:PublishableKey"]);

    public async Task<VerifiedSellerDocument?> VerifyAsync(
        Guid authUserId, string objectPath, string accessToken, CancellationToken cancellationToken)
        => await VerifyObjectAsync(authUserId, objectPath, accessToken, "seller-verification", false, cancellationToken);

    public async Task<VerifiedSellerDocument?> VerifyPublicMediaAsync(
        Guid authUserId, string objectPath, string accessToken, CancellationToken cancellationToken)
        => await VerifyObjectAsync(authUserId, objectPath, accessToken, "seller-shop-media", true, cancellationToken);

    public async Task<VerifiedSellerDocument?> VerifyProductMediaAsync(
        Guid authUserId, string objectPath, string accessToken, CancellationToken cancellationToken)
        => await VerifyObjectAsync(authUserId, objectPath, accessToken, "product-media", false, cancellationToken, true);

    private static readonly SemaphoreSlim VerificationAdmission = new(2, 2);
    private async Task<VerifiedSellerDocument?> VerifyObjectAsync(
        Guid authUserId, string objectPath, string accessToken, string bucket, bool publicObject,
        CancellationToken cancellationToken, bool allowVideo = false)
    {
        if (!await VerificationAdmission.WaitAsync(0, cancellationToken)) return null;
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(30));
        try { return await VerifyObjectCore(authUserId, objectPath, accessToken, bucket, publicObject, deadline.Token, allowVideo); }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { return null; }
        finally { VerificationAdmission.Release(); }
    }

    private async Task<VerifiedSellerDocument?> VerifyObjectCore(
        Guid authUserId, string objectPath, string accessToken, string bucket, bool publicObject,
        CancellationToken cancellationToken, bool allowVideo = false)
    {
        if (!IsConfigured) return null;
        var match = (allowVideo ? ProductMediaPathPattern : ObjectPathPattern).Match(objectPath);
        if (!match.Success || match.Groups["owner"].Value != authUserId.ToString("D"))
            return null;

        var extension = match.Groups["extension"].Value;
        var expectedMime = extension switch
        {
            "jpg" or "jpeg" => "image/jpeg",
            "png" => "image/png",
            "webp" => "image/webp",
            "mp4" when allowVideo => "video/mp4",
            _ => null,
        };
        if (expectedMime is null) return null;

        var projectUrl = configuration["Supabase:Url"]!.TrimEnd('/');
        var objectUrl = $"{projectUrl}/storage/v1/object/{(publicObject ? "public" : "authenticated")}/{bucket}/{objectPath}";
        using var request = new HttpRequestMessage(HttpMethod.Get, objectUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Headers.Add("apikey", configuration["Supabase:PublishableKey"]!);
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (!response.IsSuccessStatusCode) return null;

        var mime = response.Content.Headers.ContentType?.MediaType;
        var length = response.Content.Headers.ContentLength;
        if (mime != expectedMime || length is <= 0 or > MaximumBytes) return null;

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var bytes = await UploadFileRules.ReadBoundedAsync(stream, cancellationToken);
        if (bytes is null || (length is long declared && bytes.Length != declared)) return null;
        if (expectedMime == "video/mp4") {
            // Bounded container identification only; no video decoding or malware claim.
            if (bytes.Length < 12 || !bytes.AsSpan(4, 4).SequenceEqual("ftyp"u8)) return null;
        } else if (!UploadFileRules.ValidContent(bytes, expectedMime)) return null;
        var malware = scanner ?? new UploadMalwareScanner(configuration);
        if (malware.Enabled) {
            await using var pending = new MemoryStream(bytes, writable: false);
            if (await malware.ScanAsync(pending, cancellationToken) != MalwareVerdict.Clean) return null;
        }
        return new VerifiedSellerDocument(objectPath, expectedMime, bytes.Length);
    }
}
