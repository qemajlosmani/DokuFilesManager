using DokuFilesManager.Application.Abstraction;
using DokuFilesManager.Contracts.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DokuFilesManager.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class AuthenticationController : ControllerBase
{
    private readonly IAuthenticationService _auth;
    public AuthenticationController(IAuthenticationService auth)
    {
        _auth = auth;
    }

    [HttpPost("login")]
    [EnableRateLimiting(RateLimits.Login)]
    public async Task<LoginResponse> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var result = await _auth.Login(request, ct);
        return result;
    }


    [HttpPost("forgot-password")]
    [EnableRateLimiting(RateLimits.Links)]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword([FromBody] RequestPasswordResetRequest request, CancellationToken ct)
    {
        var result = await _auth.RequestPasswordReset(request, ct);
        return Ok(result);
    }

    [AllowAnonymous]
    [HttpPost("reset-password")]
    [EnableRateLimiting(RateLimits.Links)]
    public async Task<ResetPasswordResponse> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken ct)
    {
        var result = await _auth.ResetPassword(request, ct);
        return result;
    }


    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<RefreshTokenResponse> Refresh(CancellationToken ct)
    {
        return await _auth.RefreshToken(ct);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await _auth.Logout(ct);
        return NoContent();
    }

}
