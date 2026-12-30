using DokuFilesManager.Application.Abstraction;
using DokuFilesManager.Contracts.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;

namespace DokuFilesManager.API.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public sealed class ProfileController : ControllerBase
{
    private readonly IUserService _users;

    public ProfileController(IUserService users)
    {
        _users = users;
    }
    [HttpGet]
    public async Task<IActionResult> GetMyProfile(CancellationToken ct)
    {
        var userId = RequireUserId();
        var profile = await _users.GetUserById(userId, ct);
        return Ok(profile);
    }

    [HttpPatch]
    public async Task<IActionResult> UpdateMyProfile([FromBody] UpdateProfileRequest request, CancellationToken ct)
    {
        var userId = RequireUserId();
        var updated = await _users.UpdateProfile(userId, request, ct);
        return Ok(updated);
    }

    [HttpPost("change-password")]
    [EnableRateLimiting(RateLimits.Login)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken ct)
    {
        var userId = RequireUserId();
        var result = await _users.ChangePassword(userId, request, ct);
        return Ok(result);
    }

    //MFA
    [HttpGet("mfa/setup")]
    public async Task<IActionResult> GetMfaSetup(CancellationToken ct)
    {
        var userId = RequireUserId();
        var result = await _users.SetupMfa(userId, ct);
        return Ok(result);
    }

    [HttpPost("mfa/enable")]
    [EnableRateLimiting(RateLimits.Login)]
    public async Task<IActionResult> EnableMfa([FromBody] EnableMfaRequest request, CancellationToken ct)
    {
        var userId = RequireUserId();
        var result = await _users.EnableMfa(userId, request.TotpCode, ct);
        return Ok(result);
    }

    [HttpPost("mfa/disable")]
    [EnableRateLimiting(RateLimits.Login)]
    public async Task<IActionResult> DisableMfa([FromBody] DisableMfaRequest request, CancellationToken ct)
    {
        var userId = RequireUserId();
        var result = await _users.DisableMfa(userId, request.Password, ct);
        return Ok(result);
    }

    // Helper
    private int RequireUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                 ?? User.FindFirst("sub")?.Value;

        if (!int.TryParse(claim, out var id))
            throw new UnauthorizedAccessException("Invalid or missing user identity claim.");

        return id;
    }
}