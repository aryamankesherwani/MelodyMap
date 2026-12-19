namespace MelodyMap.Web.Services;

/// <summary>
/// Counts outgoing iTunes requests in a one-minute window so the whole app stays within the limit.
/// </summary>
public class OutgoingRateLimiter
{
    private readonly Lock _lock = new();
    private readonly int _maxRequests;
    private readonly TimeSpan _window;
    private readonly TimeProvider _timeProvider;
    private DateTimeOffset _windowStart;
    private int _count;

    public OutgoingRateLimiter(int maxRequests = 15, TimeSpan? window = null, TimeProvider? timeProvider = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxRequests, 1);

        _maxRequests = maxRequests;
        _window = window ?? TimeSpan.FromMinutes(1);
        _timeProvider = timeProvider ?? TimeProvider.System;
        _windowStart = _timeProvider.GetUtcNow();
    }

    public bool TryAcquire()
    {
        // Lock so simultaneous requests cannot both read the old count and exceed the limit.
        lock (_lock)
        {
            var now = _timeProvider.GetUtcNow();
            if (now - _windowStart >= _window)
            {
                _windowStart = now;
                _count = 0;
            }

            if (_count >= _maxRequests)
            {
                return false;
            }

            _count++;
            return true;
        }
    }
}
