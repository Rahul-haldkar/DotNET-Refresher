# AsyncParallelismDemo

A .NET 8 Web API demonstrating asynchronous HTTP requests with bounded concurrency using `Parallel.ForEachAsync` and request cancellation using `CancellationToken`.

## Requirements

- Visual Studio 2022 (with the ASP.NET and web development workload)
- .NET 8 SDK
- Internet access to call the sample external API: `https://jsonplaceholder.typicode.com/`

## Run in Visual Studio

1. Extract the ZIP file.
2. Open `AsyncParallelismDemo.sln` in Visual Studio 2022.
3. If prompted, allow Visual Studio to restore/build the project.
4. Set `AsyncParallelismDemo` as the startup project (if it is not already).
5. Press **F5** or **Ctrl+F5**.
6. The API listens at `http://localhost:5080`.

## Test the API

Open `AsyncParallelismDemo.http` in Visual Studio and run the requests, or use curl:

```bash
curl -X POST "http://localhost:5080/api/users/profiles" ^
  -H "Content-Type: application/json" ^
  -d "{"userIds":["1","2","3","4","5"],"maxDegreeOfParallelism":2}"
```

The sample uses JSONPlaceholder's `/users/{id}` endpoint. It is a public demo API, not a production dependency.

## How it works

- `Parallel.ForEachAsync` processes the indexes of the supplied user IDs.
- `MaxDegreeOfParallelism` limits the number of active iterations (and therefore active HTTP calls in this implementation).
- Each request passes the iteration's cancellation token to `GetFromJsonAsync`.
- ASP.NET Core supplies the action's `CancellationToken`; when the client disconnects or cancels the request, cancellation is propagated to the parallel loop and HTTP calls.
- Results are written into an array by input index, preserving the original user ID order.

## Important notes

- The controller validates the concurrency value to be between 1 and 50. Adjust this policy to suit your upstream API's rate limits.
- This sample fails the whole operation if an HTTP request fails. For production, consider per-user error results, retry with exponential backoff, and handling HTTP 429 responses according to the upstream `Retry-After` header.
- The demo endpoint is intended for learning. Do not send real personal data to the public JSONPlaceholder service.
