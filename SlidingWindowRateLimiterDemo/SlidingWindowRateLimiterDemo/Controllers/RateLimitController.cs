using Microsoft.AspNetCore.Mvc;
using SlidingWindowRateLimiterDemo.Services;

namespace SlidingWindowRateLimiterDemo.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class RateLimitController : ControllerBase
{
    private readonly ISlidingWindowRateLimiter _rateLimiter;

    public RateLimitController(ISlidingWindowRateLimiter rateLimiter)
    {
        _rateLimiter = rateLimiter;
    }

    [HttpGet("check/{clientId}")]
    public IActionResult Check(
        string clientId,
        [FromQuery] int maxRequests = 5,
        [FromQuery] int windowSeconds = 60)
    {
        if (maxRequests <= 0 || maxRequests > 10000)
            return BadRequest("maxRequests must be between 1 and 10000.");

        if (windowSeconds <= 0 || windowSeconds > 86400)
            return BadRequest("windowSeconds must be between 1 and 86400.");

        var result = _rateLimiter.TryAcquire(
            clientId,
            maxRequests,
            TimeSpan.FromSeconds(windowSeconds));

        Response.Headers["X-RateLimit-Limit"] = maxRequests.ToString();
        Response.Headers["X-RateLimit-Remaining"] = result.RemainingRequests.ToString();

        if (!result.IsAllowed)
        {
            Response.Headers["Retry-After"] =
                Math.Max(1, (int)Math.Ceiling(result.RetryAfter!.Value.TotalSeconds)).ToString();

            return StatusCode(StatusCodes.Status429TooManyRequests, new
            {
                message = "Rate limit exceeded.",
                clientId,
                retryAfterSeconds = Math.Ceiling(result.RetryAfter.Value.TotalSeconds),
                windowEndsAtUtc = result.WindowEndsAt
            });
        }

        return Ok(new
        {
            message = "Request allowed.",
            clientId,
            result.RemainingRequests,
            windowEndsAtUtc = result.WindowEndsAt
        });
    }
}
