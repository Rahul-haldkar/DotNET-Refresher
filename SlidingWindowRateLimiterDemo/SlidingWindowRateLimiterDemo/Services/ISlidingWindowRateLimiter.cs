using SlidingWindowRateLimiterDemo.Models;

namespace SlidingWindowRateLimiterDemo.Services;

public interface ISlidingWindowRateLimiter
{
    RateLimitResult TryAcquire(
        string clientId,
        int maxRequests,
        TimeSpan window);
}
