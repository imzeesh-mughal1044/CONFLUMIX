using Microsoft.Extensions.Configuration;

namespace Conflumix.Api;

/// <summary>Server-only startup coordination. Manual evaluation and reads do not use this setting.</summary>
internal static class HavenMatchingSchedule
{
    internal const string ConfigurationKey = "Haven:Matching:ScheduledEnabled";
    internal static bool Enabled(IConfiguration configuration) => configuration.GetValue(ConfigurationKey, true);
}
