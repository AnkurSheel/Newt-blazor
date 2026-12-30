namespace NetWorthTracker.UI.Tests.TestHelpers;

internal sealed class FixedClock(DateTimeOffset now, TimeZoneInfo? timeZone = null) : TimeProvider
{
    public override DateTimeOffset GetUtcNow()
    {
        return now;
    }

    public override TimeZoneInfo LocalTimeZone => timeZone ?? TimeZoneInfo.Utc;
}
