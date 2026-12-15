namespace WPPTEST.Tests;

internal sealed class TestTimeProvider(DateTime localNow) : TimeProvider
{
    public DateTime Now { get; set; } = localNow;

    public override DateTimeOffset GetUtcNow() => new(DateTime.SpecifyKind(Now, DateTimeKind.Utc));

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}
