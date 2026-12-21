namespace QuickBite.IntegrationTests.Support;

/// <summary>
/// A clock tests can set freely, backwards included, which FakeTimeProvider does not allow.
/// Tests share one API host, so the clock is reset to <see cref="QuickBiteApiFactory.StartTime"/> before each test.
/// </summary>
public sealed class TestClock(DateTimeOffset start) : TimeProvider
{
    private DateTimeOffset _utcNow = start;

    public override DateTimeOffset GetUtcNow() => _utcNow;

    public void Set(DateTimeOffset utcNow) => _utcNow = utcNow;
}
