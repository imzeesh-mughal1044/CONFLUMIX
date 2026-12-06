namespace Conflumix.Api;

public sealed class SupabaseOptions
{
    public const string SectionName = "Supabase";

    public string? Url { get; set; }
    public string? PublishableKey { get; set; }
    public string? JwtIssuer { get; set; }
    public string JwtAudience { get; set; } = "authenticated";
    public bool UseJwks { get; set; } = true;
    public string? JwtSecret { get; set; }
}
