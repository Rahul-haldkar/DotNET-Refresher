namespace SlidingWindowRateLimiterDemo.Services;

/// <summary>
/// Periodically removes client-state entries that have been inactive for one hour.
/// </summary>
public sealed class RateLimitCleanupService : BackgroundService
{
    private readonly InMemorySlidingWindowRateLimiter _limiter;
    private readonly ILogger<RateLimitCleanupService> _logger;

    public RateLimitCleanupService(
        InMemorySlidingWindowRateLimiter limiter,
        ILogger<RateLimitCleanupService> logger)
    {
        _limiter = limiter;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            var removed = _limiter.CleanupInactiveClients();

            if (removed > 0)
                _logger.LogInformation("Removed {Count} inactive rate-limit client entries.", removed);
        }
    }
}
