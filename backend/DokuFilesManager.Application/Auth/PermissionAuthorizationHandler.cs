using DokuFilesManager.Domain.Entities.Users;
using DokuFilesManager.Domain.Enums;
using DokuFilesManager.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Security.Claims;

namespace DokuFilesManager.Application.Auth;

public sealed class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    private readonly DataContext _db;
    private readonly ILogger<PermissionAuthorizationHandler> _logger;

    public PermissionAuthorizationHandler(
        DataContext db,
        ILogger<PermissionAuthorizationHandler> logger)
    {
        _db = db;
        _logger = logger;
    }

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        var userIdClaim = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                          ?? context.User.FindFirst("sub")?.Value
                          ?? context.User.FindFirst("userId")?.Value;

        if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out var userId))
        {
            _logger.LogDebug("Authorization failed: no valid user ID in claims");
            return;
        }

        // Read the group from the database rather than the token, so that a changed
        // group or a suspended account takes effect at once.
        var user = await _db.users
            .AsNoTracking()
            .Where(u => u.UserId == userId)
            .Select(u => new { u.UserGroupId, u.Status, u.LockedUntil, GroupIsActive = u.UserGroup.IsActive })
            .FirstOrDefaultAsync();

        if (user is null || user.Status != UserStatus.Active || user.LockedUntil > DateTimeOffset.UtcNow)
        {
            _logger.LogWarning("User {UserId} denied access: account is not active", userId);
            return;
        }

        if (user.UserGroupId == UserGroup.AdministratorsId)
        {
            context.Succeed(requirement);
            return;
        }

        if (!user.GroupIsActive)
            return;

        var permissions = await LoadPermissionsAsync(user.UserGroupId);

        if (HasPermission(permissions, requirement.ResourceCode, requirement.Action))
        {
            _logger.LogDebug("User {UserId} authorized for {Resource}:{Action}",
                userId, requirement.ResourceCode, requirement.Action);
            context.Succeed(requirement);
        }
        else
        {
            _logger.LogWarning("User {UserId} denied access to {Resource}:{Action}",
                userId, requirement.ResourceCode, requirement.Action);
        }
    }
    private async Task<List<PermissionEntry>> LoadPermissionsAsync(int userGroupId)
    {
        var permissions = await (
            from gp in _db.user_group_permissions
            where gp.UserGroupId == userGroupId
            join pt in _db.user_permission_default_tasks on gp.UserPermissionDefaultTaskId equals pt.UserPermissionDefaultTaskId
            where pt.IsActive
            select new PermissionEntry
            {
                ResourceCode = pt.TaskName.ToLower(),
                CanCreate = gp.CanCreate,
                CanRead = gp.CanRead,
                CanUpdate = gp.CanUpdate,
                CanDelete = gp.CanDelete,
                Category = pt.Category
            }
        ).ToListAsync();

        return permissions;
    }

    private static bool HasPermission(
        List<PermissionEntry> permissions,
        string resourceCode,
        PermissionAction action)
    {
        var entry = permissions.FirstOrDefault(p =>
            p.ResourceCode.Equals(resourceCode, StringComparison.OrdinalIgnoreCase));

        if (entry is null)
            return false;

        return action switch
        {
            PermissionAction.Create => entry.CanCreate,
            PermissionAction.Read => entry.CanRead,
            PermissionAction.Update => entry.CanUpdate,
            PermissionAction.Delete => entry.CanDelete,
            _ => false
        };
    }
}

public sealed class PermissionEntry
{
    public string ResourceCode { get; set; } = string.Empty;
    public bool CanCreate { get; set; }
    public bool CanRead { get; set; }
    public bool CanUpdate { get; set; }
    public bool CanDelete { get; set; }
    public string Category { get; set; } = "General";
}