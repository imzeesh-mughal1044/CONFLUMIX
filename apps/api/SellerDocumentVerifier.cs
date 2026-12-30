using System.Net.Http.Headers;
using System.Text.RegularExpressions;

namespace Conflumix.Api;

public sealed record VerifiedSellerDocument(string ObjectPath, string MimeType, long ByteSize);

// Uses the caller's validated JWT and the publishable project key. No service key is used.
public sealed class SellerDocumentVerifier(HttpClient http, IConfiguration configuration, UploadMalwareScanner? scanner = null)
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

    private async Task<VerifiedSellerDocument?> VerifyObjectAsync(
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
        var header = new byte[12];
        var read = 0;
        while (read < header.Length)
        {
            var count = await stream.ReadAsync(header.AsMemory(read), cancellationToken);
            if (count == 0) break;
            read += count;
        }
        if (expectedMime == "video/mp4"
            ? read < 12 || !header.AsSpan(4, 4).SequenceEqual("ftyp"u8)
            : !HasImageSignature(expectedMime, header.AsSpan(0, read))) return null;

        var malware = scanner ?? new UploadMalwareScanner(configuration);
        if (malware.Enabled) {
            using var pending = new MemoryStream();
            pending.Write(header, 0, read);
            var chunk = new byte[16384];
            int received;
            while ((received = await stream.ReadAsync(chunk, cancellationToken)) > 0) {
                if (pending.Length + received > MaximumBytes) return null;
                pending.Write(chunk, 0, received);
            }
            if (length is long declared && pending.Length != declared) return null;
            pending.Position = 0;
            if (await malware.ScanAsync(pending, cancellationToken) != MalwareVerdict.Clean) return null;
            return new VerifiedSellerDocument(objectPath, expectedMime, pending.Length);
        }

        long byteSize;
        if (length is long knownLength)
        {
            byteSize = knownLength;
        }
        else
        {
            byteSize = read;
            var buffer = new byte[16384];
            int count;
            while ((count = await stream.ReadAsync(buffer, cancellationToken)) > 0)
            {
                byteSize += count;
                if (byteSize > MaximumBytes) return null;
            }
        }
        return byteSize > 0 ? new VerifiedSellerDocument(objectPath, expectedMime, byteSize) : null;
    }

    private static bool HasImageSignature(string mime, ReadOnlySpan<byte> header) => mime switch
    {
        "image/jpeg" => header.Length >= 3 && header[0] == 0xff && header[1] == 0xd8 && header[2] == 0xff,
        "image/png" => header.Length >= 8 && header[..8].SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
        "image/webp" => header.Length >= 12 &&
                        header[..4].SequenceEqual("RIFF"u8) && header.Slice(8, 4).SequenceEqual("WEBP"u8),
        _ => false,
    };
}
