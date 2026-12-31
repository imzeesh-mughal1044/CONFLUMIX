using System.Buffers.Binary;
using System.Globalization;

namespace Conflumix.Api;

/// <summary>Bounded admission checks, not malware detection or a full document decoder.</summary>
public static class UploadFileRules
{
    public const int MaximumBytes = 5 * 1024 * 1024;
    public static bool SafeName(string name, string mime)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 255 || name != name.Trim() ||
            name.EndsWith('.') || name.IndexOfAny(['/', '\\', ':']) >= 0 ||
            name.Any(c => char.IsControl(c) || CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.Format)) return false;
        var parts = name.Split('.');
        if (parts.Length < 2 || parts.Any(string.IsNullOrEmpty)) return false;
        string[] dangerous = ["exe", "com", "bat", "cmd", "ps1", "js", "vbs", "scr", "dll", "html", "htm", "svg", "msi", "lnk"];
        if (parts.Skip(1).Any(p => dangerous.Contains(p, StringComparer.OrdinalIgnoreCase))) return false;
        return (mime, parts[^1].ToLowerInvariant()) is
            ("image/png", "png") or ("image/jpeg", "jpg" or "jpeg") or ("image/webp", "webp") or ("application/pdf", "pdf");
    }

    public static async Task<byte[]?> ReadBoundedAsync(Stream stream, CancellationToken ct)
    {
        using var output = new MemoryStream();
        var chunk = new byte[16384];
        int read;
        while ((read = await stream.ReadAsync(chunk, ct)) > 0) {
            if (output.Length + read > MaximumBytes) return null;
            await output.WriteAsync(chunk.AsMemory(0, read), ct);
        }
        return output.Length == 0 ? null : output.ToArray();
    }

    private static bool Dimensions(uint width, uint height) => width is > 0 and <= 8192 &&
        height is > 0 and <= 8192 && (ulong)width * height <= 40000000;

    public static bool ValidContent(byte[] bytes, string mime)
    {
        if (bytes.Length is < 12 or > MaximumBytes) return false;
        if (mime is "image/png" or "image/jpeg") return ProfilePhotoRules.Valid(bytes, mime);
        if (mime == "application/pdf") {
            // No PDF rendering, decompression, script execution or claim of sanitization.
            var b = bytes.AsSpan();
            if (!b[..5].SequenceEqual("%PDF-"u8) || b.Length < 16 ||
                b[5] is not ((byte)'1' or (byte)'2') || b[6] != '.' || b[7] is < (byte)'0' or > (byte)'9') return false;
            var end = b.LastIndexOf("%%EOF"u8);
            return end >= 8 && b.Length - end <= 1024 &&
                b[(end + 5)..].IndexOfAnyExcept([(byte)' ', (byte)'\r', (byte)'\n', (byte)'\t']) < 0;
        }
        if (mime != "image/webp") return false;
        var data = bytes.AsSpan();
        if (!data[..4].SequenceEqual("RIFF"u8) || !data.Slice(8, 4).SequenceEqual("WEBP"u8) ||
            BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(4, 4)) != data.Length - 8) return false;
        var offset = 12; var dimensions = false; var image = false;
        static uint U24(ReadOnlySpan<byte> b) => (uint)(b[0] | b[1] << 8 | b[2] << 16);
        while (offset + 8 <= data.Length) {
            var size = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(offset + 4, 4));
            if (size > MaximumBytes || offset + 8L + size > data.Length) return false;
            var type = data.Slice(offset, 4); var payload = data.Slice(offset + 8, (int)size);
            if (type.SequenceEqual("VP8X"u8)) {
                if (size != 10 || !Dimensions(U24(payload[4..]) + 1, U24(payload[7..]) + 1)) return false;
                dimensions = true;
            }
            if (type.SequenceEqual("VP8 "u8)) {
                if (size < 10 || !payload.Slice(3, 3).SequenceEqual(new byte[] { 157, 1, 42 }) ||
                    !Dimensions((uint)(BinaryPrimitives.ReadUInt16LittleEndian(payload[6..]) & 0x3fff),
                        (uint)(BinaryPrimitives.ReadUInt16LittleEndian(payload[8..]) & 0x3fff))) return false;
                dimensions = image = true;
            }
            if (type.SequenceEqual("VP8L"u8)) {
                if (size < 5 || payload[0] != 0x2f) return false;
                var bits = BinaryPrimitives.ReadUInt32LittleEndian(payload[1..]);
                if (!Dimensions((bits & 0x3fff) + 1, ((bits >> 14) & 0x3fff) + 1)) return false;
                dimensions = image = true;
            }
            // Existing animated WebP attachments/media remain supported; no frame decoding occurs.
            if (type.SequenceEqual("ANMF"u8)) {
                if (size < 16 || !dimensions || !Dimensions(U24(payload[6..]) + 1, U24(payload[9..]) + 1)) return false;
                image = true;
            }
            offset += 8 + (int)size + ((int)size & 1);
        }
        return dimensions && image && offset == data.Length;
    }
}
