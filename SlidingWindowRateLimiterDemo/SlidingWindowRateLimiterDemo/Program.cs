using SlidingWindowRateLimiterDemo.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddSingleton<InMemorySlidingWindowRateLimiter>();
builder.Services.AddSingleton<ISlidingWindowRateLimiter>(sp => sp.GetRequiredService<InMemorySlidingWindowRateLimiter>());
builder.Services.AddHostedService<RateLimitCleanupService>();

var app = builder.Build();

app.MapGet("/", () => Results.Ok(new
{
    message = "Sliding Window Rate Limiter API is running.",
    endpoint = "GET /api/ratelimit/check/{clientId}?maxRequests=5&windowSeconds=60"
}));

app.MapControllers();

app.Run();
