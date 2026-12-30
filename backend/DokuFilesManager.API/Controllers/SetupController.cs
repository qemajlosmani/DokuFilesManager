using DokuFilesManager.Contracts.Setup;
using DokuFilesManager.Domain.Entities.Users;
using DokuFilesManager.Domain.Enums;
using DokuFilesManager.Infrastructure.Persistence;
using DokuFilesManager.Infrastructure.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DokuFilesManager.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class SetupController : ControllerBase
{
    private readonly DataContext _context;
    private readonly PasswordHasher<User> _hasher;
    private readonly ILogger<SetupController> _logger;

    public SetupController(DataContext context, PasswordHasher<User> hasher, ILogger<SetupController> logger)
    {
        _context = context;
        _hasher = hasher;
        _logger = logger;
    }

    [HttpGet("status")]
    public async Task<SetupStatusResponse> GetStatus(CancellationToken ct)
    {
        var anyUserExists = await _context.users.AnyAsync(ct);
        return new SetupStatusResponse { IsSetupRequired = !anyUserExists };
    }

    [HttpPost("initialize")]
    public async Task<IActionResult> Initialize([FromBody] SetupRequest request, CancellationToken ct)
    {
        var anyUserExists = await _context.users.AnyAsync(ct);
        if (anyUserExists)
            return Conflict(new { message = "Setup is already complete. This endpoint is permanently disabled." });

        if (string.IsNullOrWhiteSpace(request.Email))
            return BadRequest(new { message = "Email is required." });

        if (string.IsNullOrWhiteSpace(request.DisplayName))
            return BadRequest(new { message = "Display name is required." });

        if (string.IsNullOrWhiteSpace(request.Password))
            return BadRequest(new { message = "Password is required." });

        if (!PasswordPolicy.IsValid(request.Password))
            return BadRequest(new
            {
                message = "Password must be at least 12 characters and include uppercase letters, " +
                           "lowercase letters, a digit, and a special character."
            });

        if (request.Password != request.ConfirmPassword)
            return BadRequest(new { message = "Passwords do not match." });

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var adminGroup = await _context.user_groups
            .FirstOrDefaultAsync(g => g.UserGroupId == UserGroup.AdministratorsId, ct);

        if (adminGroup == null)
        {
            adminGroup = new UserGroup
            {
                UserGroupId = UserGroup.AdministratorsId,
                Name = "Administrator",
                Description = "System administrators with full access to all features",
                IsActive = true
            };
            _context.user_groups.Add(adminGroup);
            await _context.SaveChangesAsync(ct);
        }

        var user = new User
        {
            Email = normalizedEmail,
            DisplayName = request.DisplayName.Trim(),
            Status = UserStatus.Active,
            MfaEnabled = false,
            FailedLoginCount = 0,
            UserGroupId = UserGroup.AdministratorsId
        };

        user.Password = _hasher.HashPassword(user, request.Password);

        _context.users.Add(user);
        await _context.SaveChangesAsync(ct);

        _logger.LogInformation("Initial administrator created during first-run setup: {Email}", normalizedEmail);

        return Ok(new { message = "Setup complete. You can now log in." });
    }
}