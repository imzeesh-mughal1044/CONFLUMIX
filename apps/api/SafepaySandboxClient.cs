using System.Net.Http.Json;
using System.Text.Json;

namespace Conflumix.Api;

public sealed class SafepaySandboxClient(HttpClient http, IConfiguration configuration)
{
    private const string Host = "https://sandbox.api.getsafepay.com";

    public bool IsConfigured => string.Equals(configuration["Safepay:Environment"],"sandbox",StringComparison.OrdinalIgnoreCase) &&
        HasMerchantKeyFormat(configuration["Safepay:ApiKey"]) &&
        !string.IsNullOrWhiteSpace(configuration["Safepay:SecretKey"]);

    private static bool HasMerchantKeyFormat(string? value) =>
        value is not null && value.StartsWith("sec_",StringComparison.Ordinal) &&
        Guid.TryParseExact(value[4..],"D",out _);

    public async Task<string> StartAsync(
        Guid orderId,long amountMinor,CancellationToken ct)
        => await StartAsync(orderId,amountMinor,"trove",ct);

    public async Task<string> StartAsync(Guid subjectId,long amountMinor,string marketplace,CancellationToken ct)
    {
        if(marketplace is not ("trove" or "reuse" or "forge" or "haven"))throw new ArgumentOutOfRangeException(nameof(marketplace));
        if (!IsConfigured) throw new InvalidOperationException("Safepay Sandbox is not configured.");
        var apiKey=configuration["Safepay:ApiKey"]!;
        using var setup=await SendAsync(HttpMethod.Post,"/order/payments/v3/",new {
            merchant_api_key=apiKey,intent="CYBERSOURCE",mode="payment",entry_mode="raw",
            // Safepay rejects arbitrary metadata keys (including contribution_id).
            // order_id is the provider reference for any subject; domain identity
            // and marketplace isolation remain in our payment/attempt records.
            currency="PKR",amount=amountMinor,metadata=new { source="hosted",order_id=subjectId.ToString() },
            include_fees=false
        },ct);
        var tracker=setup.RootElement.GetProperty("data").GetProperty("tracker")
            .GetProperty("token").GetString();
        if (string.IsNullOrWhiteSpace(tracker) || !tracker.StartsWith("track_",StringComparison.Ordinal))
            throw new InvalidOperationException("Safepay did not return a valid tracker.");
        return tracker;
    }

    public async Task<string> ResumeAsync(Guid orderId,string tracker,CancellationToken ct)
        => await ResumeAsync(orderId,tracker,"trove",ct);

    public async Task<string> ResumeAsync(Guid orderId,string tracker,string marketplace,CancellationToken ct)
    {
        if(marketplace is not ("trove" or "reuse" or "forge" or "haven"))
            throw new ArgumentOutOfRangeException(nameof(marketplace));
        if (!IsConfigured || !tracker.StartsWith("track_",StringComparison.Ordinal) || tracker.Length>200)
            throw new InvalidOperationException("Safepay checkout cannot be resumed.");
        using var passport=await SendAsync(HttpMethod.Post,"/client/passport/v1/token",new { },ct);
        var token=passport.RootElement.GetProperty("data").GetString();
        if (string.IsNullOrWhiteSpace(token))
            throw new InvalidOperationException("Safepay did not return a checkout authentication token.");
        var returnBase=configuration["Safepay:ReturnBaseUrl"]?.TrimEnd('/') ?? "http://localhost:3000";
        if (!Uri.TryCreate(returnBase,UriKind.Absolute,out var baseUri) ||
            !(baseUri.Scheme=="https" ||
              (baseUri.Scheme=="http" && baseUri.IsLoopback)))
            throw new InvalidOperationException("Safepay return URL must use HTTPS or local loopback HTTP.");
        var returnUrl=marketplace=="haven"?$"{returnBase}/account/donations/contributions?verifyPayment={orderId}":marketplace=="forge"?$"{returnBase}/dashboard/tasks/work/{orderId}?verifyPayment=1#payment"
            :$"{returnBase}/{(marketplace=="trove"?"new-products":"reuse")}/checkout/result/{orderId}";
        var query=new Dictionary<string,string> {
            ["tbt"]=token,["tracker"]=tracker,["order_id"]=orderId.ToString(),
            ["environment"]="sandbox",["source"]="hosted",
            ["redirect_url"]=returnUrl,
            ["cancel_url"]=returnUrl
        };
        var url=$"{Host}/embedded/?{string.Join('&',query.Select(x=>$"{Uri.EscapeDataString(x.Key)}={Uri.EscapeDataString(x.Value)}"))}";
        return url;
    }

    public async Task<(string State,long AmountMinor,string Currency,string Tracker)> FetchAsync(
        string tracker,CancellationToken ct)
    {
        if (!IsConfigured || !tracker.StartsWith("track_",StringComparison.Ordinal) || tracker.Length>200)
            throw new InvalidOperationException("Safepay tracker verification is unavailable.");
        using var result=await SendAsync(HttpMethod.Get,
            $"/reporter/api/v1/payments/{Uri.EscapeDataString(tracker)}",null,ct);
        var value=result.RootElement.GetProperty("data");
        var quote=value.GetProperty("purchase_totals").GetProperty("quote_amount");
        return (value.GetProperty("state").GetString()??"",
            quote.GetProperty("amount").GetInt64(),quote.GetProperty("currency").GetString()??"",
            value.GetProperty("token").GetString()??"");
    }

    private async Task<JsonDocument> SendAsync(HttpMethod method,string path,object? payload,CancellationToken ct)
    {
        using var message=new HttpRequestMessage(method,$"{Host}{path}");
        message.Headers.TryAddWithoutValidation("X-SFPY-MERCHANT-SECRET",configuration["Safepay:SecretKey"]);
        if (payload is not null) message.Content=JsonContent.Create(payload);
        using var response=await http.SendAsync(message,HttpCompletionOption.ResponseHeadersRead,ct);
        response.EnsureSuccessStatusCode();
        await using var stream=await response.Content.ReadAsStreamAsync(ct);
        return await JsonDocument.ParseAsync(stream,cancellationToken:ct);
    }
}
