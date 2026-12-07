namespace Conflumix.Api;

public sealed class SupabaseOptions
{
    public const string SectionName = "Supabase";

    public string? Url { get; set; }
    public string? PublishableKey { get; set; }
    // Server-only key used exclusively by the API media proxy. Never expose this
    // through browser configuration or a NEXT_PUBLIC_* variable.
    public string? SecretKey { get; set; }
    public string? JwtIssuer { get; set; }
    public string JwtAudience { get; set; } = "authenticated";
    public bool UseJwks { get; set; } = true;
    public string? JwtSecret { get; set; }
}
