using System.Collections.Concurrent;
using System.Net.Http.Json;
using AsyncParallelismDemo.Models;

namespace AsyncParallelismDemo.Services;

public sealed class UserProfileService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<UserProfileService> _logger;

    public UserProfileService(
        HttpClient httpClient,
        ILogger<UserProfileService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<IReadOnlyList<UserProfile?>> GetUserProfilesAsync(
        IReadOnlyList<string> userIds,
        int maxDegreeOfParallelism,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(userIds);

        if (maxDegreeOfParallelism < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxDegreeOfParallelism),
                "MaxDegreeOfParallelism must be at least 1.");
        }

        // Store results by input index so the returned list preserves input order.
        var profiles = new UserProfile?[userIds.Count];

        var options = new ParallelOptions
        {
            MaxDegreeOfParallelism = maxDegreeOfParallelism,
            CancellationToken = cancellationToken
        };

        await Parallel.ForEachAsync(
            Enumerable.Range(0, userIds.Count),
            options,
            async (index, token) =>
            {
                var userId = userIds[index];

                try
                {
                    _logger.LogInformation(
                        "Fetching profile for user {UserId}", userId);

                    profiles[index] =
                        await _httpClient.GetFromJsonAsync<UserProfile>(
                            $"users/{Uri.EscapeDataString(userId)}",
                            token);
                }
                catch (HttpRequestException ex)
                {
                    _logger.LogError(
                        ex, "HTTP request failed for user {UserId}", userId);
                    throw;
                }
            });

        return profiles;
    }
}
