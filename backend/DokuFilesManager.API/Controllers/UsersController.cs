using DokuFilesManager.API.Auth;
using DokuFilesManager.Application.Abstraction;
using DokuFilesManager.Application.Extensions;
using DokuFilesManager.Contracts.Common;
using DokuFilesManager.Contracts.Users;
using DokuFilesManager.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DokuFilesManager.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IConfiguration _config;

    public UsersController(IUserService userService, IConfiguration config)
    {
        _userService = userService;
        _config = config;
    }

    [HttpPost("activate")]
    [EnableRateLimiting(RateLimits.Links)]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ActivateUserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Activate([FromBody] ActivateUserRequest request, CancellationToken ct)
        => Ok(await _userService.ActivateUser(request, ct));

    [HttpPost("resend-activation")]
    [EnableRateLimiting(RateLimits.Links)]
    [AllowAnonymous]
    public async Task<ResendActivationResponse> ResendActivation([FromBody] ResendActivationRequest request, CancellationToken ct)
    {
        return await _userService.ResendActivationEmail(request, ct);
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = "users.Read")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
        => Ok(await _userService.GetUserById(id, ct));

    [HttpGet("by-email/{email}")]
    [Authorize(Policy = "users.Read")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByEmail(string email, CancellationToken ct)
        => Ok(await _userService.GetUserByEmail(email, ct));

    [HttpGet]
    [Authorize(Policy = "users.Read")]
    [ProducesResponseType(typeof(CursorPagedResult<UserListResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<CursorPagedResult<UserListResponse>>> GetUsers(
        [FromQuery] string? cursor = null,
        [FromQuery] int pageSize = 50,
        [FromQuery] CursorDirection direction = CursorDirection.Next,
        [FromQuery] string? search = null,
        [FromQuery] string? status = null,
        CancellationToken ct = default)
    {
        var result = await _userService.GetAllUsers(pageSize, cursor, direction, search, status, ct);
        return Ok(result);
    }


    [HttpPost]
    [Authorize(Policy = "users.Create")]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest request, CancellationToken ct)
    {
        var origin = WebOrigin.ForSignedInUser(Request, _config);
        var result = await _userService.CreateUser(request, origin, ct);
        return Ok(result);
    }


    [HttpPatch("{userId:int}")]
    [Authorize(Policy = "users.Update")]
    public async Task<UpdateUserResponse> UpdateUser(int userId, [FromBody] UpdateUserRequest request, CancellationToken ct)
    {
        return await _userService.UpdateUser(userId, request, ct);
    }

    [HttpPost("{id:int}/lock")]
    [RequirePermission("users", PermissionAction.Update)]
    public async Task<IActionResult> Lock(int id, [FromBody] LockUserRequest request, CancellationToken ct)
    {
        var result = await _userService.LockUser(id, request, ct);
        return Ok(result);
    }



    [HttpPost("{id:int}/unlock")]
    [Authorize(Policy = "users.Update")]
    public async Task<IActionResult> Unlock(int id, CancellationToken ct)
    {
        var result = await _userService.UnlockUser(id, ct);
        return Ok(result);
    }


    [HttpDelete("{id:int}")]
    [Authorize(Policy = "users.Delete")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var result = await _userService.DeleteUser(id, ct);
        return Ok(result);
    }


    [HttpPost("{id:int}/resend-activation")]
    [Authorize(Policy = "users.Update")]
    public async Task<IActionResult> ResendActivationById(int id, CancellationToken ct)
        => Ok(await _userService.ResendActivationById(id, ct));


    [HttpPost("{id:int}/disable-mfa")]
    [Authorize(Policy = "users.Update")]
    public async Task<IActionResult> AdminDisableMfa(int id, CancellationToken ct)
        => Ok(await _userService.AdminDisableMfa(id, ct));

}