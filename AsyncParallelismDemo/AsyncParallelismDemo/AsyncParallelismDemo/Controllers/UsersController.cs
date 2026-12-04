using AsyncParallelismDemo.Models;
using AsyncParallelismDemo.Services;
using Microsoft.AspNetCore.Mvc;

namespace AsyncParallelismDemo.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class UsersController : ControllerBase
{
    private readonly UserProfileService _profileService;

    public UsersController(UserProfileService profileService)
    {
        _profileService = profileService;
    }

    [HttpPost("profiles")]
    [ProducesResponseType(typeof(IReadOnlyList<UserProfile>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetProfiles(
        [FromBody] GetProfilesRequest request,
        CancellationToken cancellationToken)
    {
        if (request.UserIds is null || request.UserIds.Count == 0)
        {
            return BadRequest("Provide at least one user ID.");
        }

        if (request.MaxDegreeOfParallelism < 1 ||
            request.MaxDegreeOfParallelism > 50)
        {
            return BadRequest(
                "maxDegreeOfParallelism must be between 1 and 50.");
        }

        var profiles = await _profileService.GetUserProfilesAsync(
            request.UserIds,
            request.MaxDegreeOfParallelism,
            cancellationToken);

        return Ok(profiles);
    }
}
