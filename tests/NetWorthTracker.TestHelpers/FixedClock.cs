namespace NetWorthTracker.TestHelpers;

public sealed class FixedClock : TimeProvider
{
    private readonly DateTimeOffset _now;

    public FixedClock(DateTimeOffset now, TimeZoneInfo? timeZone = null)
    {
        _now = now;
        LocalTimeZone = timeZone ?? TimeZoneInfo.Utc;
    }

    public override TimeZoneInfo LocalTimeZone { get; }

    public override DateTimeOffset GetUtcNow()
    {
        return _now;
    }
}
