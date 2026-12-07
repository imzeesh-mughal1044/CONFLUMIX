namespace Conflumix.Api;

public sealed class AnalyticsOptions
{
    public const string SectionName = "Analytics";
    public string BaseUrl { get; init; } = "http://127.0.0.1:8000";
    public int TimeoutSeconds { get; init; } = 12;
}
