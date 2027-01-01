using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Features;
using Npgsql;

namespace Conflumix.Api;

public static class SafepayWebhookEndpoints
{
    private const int MaxBodyBytes = 256 * 1024;

    public static IEndpointRouteBuilder MapSafepayWebhookEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/payments/safepay/webhook", HandleAsync)
            .AllowAnonymous()
            .RequireRateLimiting("webhook")
            .DisableAntiforgery();
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(
        HttpContext context,
        IConfiguration configuration,
        ConflumixDatabase database,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var logger = loggerFactory.CreateLogger("Conflumix.Api.SafepayWebhook");
        var secret = configuration["Safepay:WebhookSecret"];
        if (string.IsNullOrWhiteSpace(secret))
        {
            logger.LogWarning("Safepay webhook rejected because its signing secret is not configured.");
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        if (database.DataSource is null)
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);

        if (context.Request.ContentLength is > MaxBodyBytes)
            return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);

        byte[] body;
        try
        {
            await using var buffer = new MemoryStream();
            var chunk = new byte[8192];
            int read;
            while ((read = await context.Request.Body.ReadAsync(chunk, cancellationToken)) > 0)
            {
                if (buffer.Length + read > MaxBodyBytes)
                    return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
                await buffer.WriteAsync(chunk.AsMemory(0, read), cancellationToken);
            }
            if (buffer.Length is 0 or > MaxBodyBytes)
                return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
            body = buffer.ToArray();
        }
        catch (IOException)
        {
            return Results.BadRequest();
        }

        var signature = context.Request.Headers["X-SFPY-SIGNATURE"].ToString();
        if (!VerifySignature(secret, body, signature))
        {
            logger.LogWarning("Security event {SecurityEvent}.", "invalid_webhook_signature");
            return Results.Unauthorized();
        }

        string token;
        string eventType;
        string? tracker;
        string merchantKey;
        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            token = root.GetProperty("token").GetString() ?? "";
            eventType = root.GetProperty("type").GetString() ?? "";
            merchantKey = root.GetProperty("merchant_api_key").GetString() ?? "";
            tracker = root.TryGetProperty("data", out var data) &&
                data.ValueKind == JsonValueKind.Object &&
                data.TryGetProperty("tracker", out var trackerElement)
                    ? trackerElement.GetString()
                    : null;
            if (token.Length is < 5 or > 200 || eventType.Length is < 3 or > 100 || tracker?.Length > 200)
                return Results.BadRequest();
            if (!string.Equals(merchantKey, configuration["Safepay:ApiKey"], StringComparison.Ordinal))
                return Results.BadRequest();
        }
        catch (Exception error) when (error is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return Results.BadRequest();
        }

        var payload = Encoding.UTF8.GetString(body);
        try
        {
            await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
            await using var command = new NpgsqlCommand("""
                INSERT INTO app.payment_provider_event
                    (event_token, event_type, tracker_token, payload)
                VALUES (@token, @event_type, @tracker, CAST(@payload AS jsonb))
                ON CONFLICT (provider, event_token) DO NOTHING
                """, connection);
            command.Parameters.AddWithValue("token", token);
            command.Parameters.AddWithValue("event_type", eventType);
            command.Parameters.AddWithValue("tracker", (object?)tracker ?? DBNull.Value);
            command.Parameters.AddWithValue("payload", payload);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (PostgresException error)
        {
            logger.LogError("A verified Safepay event could not be persisted.; category {Category}.", error.GetType().Name);
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        return Results.Ok();
    }

    internal static bool VerifySignature(string secret, ReadOnlySpan<byte> body, string signature)
    {
        if (signature.Length != 128)
            return false;
        byte[] provided;
        try
        {
            provided = Convert.FromHexString(signature);
        }
        catch (FormatException)
        {
            return false;
        }
        var expected = HMACSHA512.HashData(Encoding.UTF8.GetBytes(secret), body);
        return CryptographicOperations.FixedTimeEquals(expected, provided);
    }
}
