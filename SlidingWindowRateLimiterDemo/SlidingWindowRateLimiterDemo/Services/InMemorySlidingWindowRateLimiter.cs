using System.Collections.Concurrent;
using SlidingWindowRateLimiterDemo.Models;

namespace SlidingWindowRateLimiterDemo.Services;

/// <summary>
/// In-memory sliding-window limiter. Each client has its own lock and timestamp queue.
/// The ConcurrentDictionary protects the client-state map; the per-client lock makes
/// checking, pruning and adding a timestamp one atomic operation for that client.
/// </summary>
public sealed class InMemorySlidingWindowRateLimiter : ISlidingWindowRateLimiter
{
    private sealed class ClientWindow
    {
        public object SyncRoot { get; } = new();
        public Queue<DateTimeOffset> RequestTimestamps { get; } = new();
        public DateTimeOffset LastAccessUtc { get; set; } = DateTimeOffset.UtcNow;
    }

    private readonly ConcurrentDictionary<string, ClientWindow> _clients =
        new(StringComparer.Ordinal);

    // A state is eligible for removal only after it has had no activity for this long.
    // It is intentionally longer than typical rate-limit windows; expired timestamps
    // are pruned on every request, while this sweep removes inactive client entries.
    private static readonly TimeSpan InactiveClientRetention = TimeSpan.FromHours(1);

    public RateLimitResult TryAcquire(
        string clientId,
        int maxRequests,
        TimeSpan window)
    {
        if (string.IsNullOrWhiteSpace(clientId))
            throw new ArgumentException("Client ID is required.", nameof(clientId));

        if (maxRequests <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxRequests), "Must be greater than zero.");

        if (window <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(window), "Window must be greater than zero.");

        var now = DateTimeOffset.UtcNow;
        var state = _clients.GetOrAdd(clientId, static _ => new ClientWindow());

        lock (state.SyncRoot)
        {
            // A concurrent cleanup may have removed this state before this caller
            // acquired its lock. Re-register this exact state if that happened.
            _clients.TryAdd(clientId, state);

            state.LastAccessUtc = now;
            var cutoff = now - window;

            // Expire timestamps at or before the start of the current sliding window.
            while (state.RequestTimestamps.Count > 0 &&
                   state.RequestTimestamps.Peek() <= cutoff)
            {
                state.RequestTimestamps.Dequeue();
            }

            if (state.RequestTimestamps.Count >= maxRequests)
            {
                var oldest = state.RequestTimestamps.Peek();
                var retryAfter = oldest + window - now;
                var windowEndsAt = oldest + window;

                return new RateLimitResult(
                    IsAllowed: false,
                    RemainingRequests: 0,
                    WindowEndsAt: windowEndsAt,
                    RetryAfter: retryAfter > TimeSpan.Zero ? retryAfter : TimeSpan.Zero);
            }

            state.RequestTimestamps.Enqueue(now);

            var nextExpiry = state.RequestTimestamps.Peek() + window;
            return new RateLimitResult(
                IsAllowed: true,
                RemainingRequests: maxRequests - state.RequestTimestamps.Count,
                WindowEndsAt: nextExpiry,
                RetryAfter: null);
        }
    }

    /// <summary>
    /// Removes old timestamps during normal traffic (in TryAcquire) and sweeps
    /// client entries that have been inactive for longer than retention.
    /// Call periodically from a hosted background service in a production app.
    /// </summary>
    public int CleanupInactiveClients(DateTimeOffset? utcNow = null)
    {
        var now = utcNow ?? DateTimeOffset.UtcNow;
        var removed = 0;

        foreach (var pair in _clients)
        {
            var state = pair.Value;
            lock (state.SyncRoot)
            {
                var timestampsExpired = state.RequestTimestamps.Count == 0 ||
                    state.RequestTimestamps.Peek() <= now - InactiveClientRetention;

                var inactive = now - state.LastAccessUtc >= InactiveClientRetention;

                if (inactive && timestampsExpired &&
                    ((ICollection<KeyValuePair<string, ClientWindow>>)_clients).Remove(
                        new KeyValuePair<string, ClientWindow>(pair.Key, state)))
                {
                    removed++;
                }
            }
        }

        return removed;
    }

    public int TrackedClientCount => _clients.Count;
}
