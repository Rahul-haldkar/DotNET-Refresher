namespace SlidingWindowRateLimiterDemo.Models;

public sealed record RateLimitResult(
    bool IsAllowed,
    int RemainingRequests,
    DateTimeOffset WindowEndsAt,
    TimeSpan? RetryAfter);
