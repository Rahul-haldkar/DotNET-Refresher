# SlidingWindowRateLimiterDemo (.NET 8)

A runnable ASP.NET Core Web API demonstrating a thread-safe, in-memory sliding-window rate limiter.

## Requirements

- Visual Studio 2022 with ASP.NET and web development workload
- .NET 8 SDK

## Run

1. Extract the ZIP.
2. Open `SlidingWindowRateLimiterDemo.sln`.
3. Set `SlidingWindowRateLimiterDemo` as the startup project.
4. Press F5 or Ctrl+F5.
5. API base URL: `http://localhost:5090`.

Use `SlidingWindowRateLimiterDemo.http` in Visual Studio to send sample requests.

## Endpoint

`GET /api/ratelimit/check/{clientId}?maxRequests=5&windowSeconds=60`

Example:
`http://localhost:5090/api/ratelimit/check/client-A?maxRequests=3&windowSeconds=20`

- First N requests within the rolling T-second window are allowed (HTTP 200).
- Further requests from the same client are rejected (HTTP 429).
- Different client IDs have independent windows.
- `Retry-After`, `X-RateLimit-Limit` and `X-RateLimit-Remaining` headers are returned.

## Design notes

- `ConcurrentDictionary<string, ClientWindow>` safely manages the client-state dictionary.
- Each client has a dedicated lock (`lock (state.SyncRoot)`), not one global lock.
- Pruning expired timestamps, checking the limit, and recording a permitted request happen inside the same per-client lock. This makes the operation atomic for each client and avoids races.
- Requests from different clients can be processed concurrently.
- Expired request timestamps are dequeued on every request for that client.
- `RateLimitCleanupService` periodically removes client entries that have been inactive for one hour, preventing unbounded growth from clients that never return.

## Important implementation note

This sample is an in-memory, single-process limiter. In a multi-instance API gateway, each instance would maintain separate counters. For a distributed deployment, use a shared store (for example Redis) and an atomic server-side operation/script.

This educational implementation accepts the configured limit/window on each request to make testing easy. In a production gateway, enforce trusted server-side policies rather than allowing callers to choose their own limits.
