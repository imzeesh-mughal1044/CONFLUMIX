namespace Conflumix.Api;

public static class TroveReturnPolicy
{
    public static int WindowDays(IConfiguration configuration)
    {
        var value=configuration.GetValue<int?>("Trove:ReturnWindowDays") ?? 7;
        return value is >= 1 and <= 90 ? value : 7;
    }

    public static DateTimeOffset Deadline(DateTime deliveredAtUtc,IConfiguration configuration) =>
        new DateTimeOffset(DateTime.SpecifyKind(deliveredAtUtc,DateTimeKind.Utc)).AddDays(WindowDays(configuration));
}
