using MelodyMap.Web.Services;

namespace MelodyMap.Tests;

public class OutgoingRateLimiterTests
{
    [Fact]
    public void TryAcquire_SlidingWindow_NeverAllowsMoreThan15InAny60SecondsAcrossBoundary()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var limiter = new OutgoingRateLimiter(maxRequests: 15, window: TimeSpan.FromMinutes(1), timeProvider: clock);

        // t = 0s: use 10 of the 15 slots.
        for (var i = 0; i < 10; i++)
        {
            Assert.True(limiter.TryAcquire());
        }

        // t = 30s: use the remaining 5 slots; a 16th request must be rejected.
        clock.Advance(TimeSpan.FromSeconds(30));
        for (var i = 0; i < 5; i++)
        {
            Assert.True(limiter.TryAcquire());
        }

        Assert.False(limiter.TryAcquire());

        // t = 59s: all 15 requests are still inside the 60-second window.
        clock.Advance(TimeSpan.FromSeconds(29));
        Assert.False(limiter.TryAcquire());

        // t = 60s: only the 10 requests from t = 0s expire; the 5 from t = 30s still count.
        clock.Advance(TimeSpan.FromSeconds(1));
        for (var i = 0; i < 10; i++)
        {
            Assert.True(limiter.TryAcquire());
        }

        Assert.False(limiter.TryAcquire());

        // t = 89s: the 5 from t = 30s and 10 from t = 60s are all still inside the window.
        clock.Advance(TimeSpan.FromSeconds(29));
        Assert.False(limiter.TryAcquire());

        // t = 90s: the 5 requests from t = 30s expire, freeing exactly 5 slots.
        clock.Advance(TimeSpan.FromSeconds(1));
        for (var i = 0; i < 5; i++)
        {
            Assert.True(limiter.TryAcquire());
        }

        Assert.False(limiter.TryAcquire());
    }

    private sealed class FakeTimeProvider : TimeProvider
    {
        private DateTimeOffset _now;

        public FakeTimeProvider(DateTimeOffset start)
        {
            _now = start;
        }

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan duration) => _now += duration;
    }
}
