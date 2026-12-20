namespace MelodyMap.Web.Services;

/// <summary>
/// Counts outgoing iTunes requests in a sliding window so the whole app stays within the limit.
/// </summary>
public class OutgoingRateLimiter
{
    private readonly Lock _lock = new();
    private readonly int _maxRequests;
    private readonly TimeSpan _window;
    private readonly TimeProvider _timeProvider;
    private readonly Queue<DateTimeOffset> _requestTimestamps = new();

    public OutgoingRateLimiter(int maxRequests = 15, TimeSpan? window = null, TimeProvider? timeProvider = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxRequests, 1);

        _maxRequests = maxRequests;
        _window = window ?? TimeSpan.FromMinutes(1);
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public bool TryAcquire()
    {
        // Lock so simultaneous requests cannot both read the old timestamps and exceed the limit.
        lock (_lock)
        {
            var now = _timeProvider.GetUtcNow();
            var cutoff = now - _window;

            // Drop timestamps that have fallen outside the sliding window.
            while (_requestTimestamps.Count > 0 && _requestTimestamps.Peek() <= cutoff)
            {
                _requestTimestamps.Dequeue();
            }

            if (_requestTimestamps.Count >= _maxRequests)
            {
                return false;
            }

            _requestTimestamps.Enqueue(now);
            return true;
        }
    }
}
