using DokuFilesManager.Application.Abstraction;
using DokuFilesManager.Application.Extensions;
using DokuFilesManager.Contracts.Common;
using DokuFilesManager.Contracts.Exceptions;
using DokuFilesManager.Contracts.Permissions;
using DokuFilesManager.Domain.Entities.Users;
using DokuFilesManager.Domain.Enums;
using DokuFilesManager.Infrastructure.Persistence;
using Mapster;
using Microsoft.EntityFrameworkCore;

namespace DokuFilesManager.Application.Services;

public class PermissionsService : IPermissionsService
{
    private readonly DataContext _context;
    private readonly IUserContext _userContext;

    public PermissionsService(DataContext context, IUserContext userContext)
    {
        _context = context;
        _userContext = userContext;
    }

    public async Task<CursorPagedResult<PermissionGroupResponse>> GetGroups(int pageSize = 50, string? cursor = null, CursorDirection direction = CursorDirection.Next, CancellationToken ct = default)
    {
        IQueryable<UserGroup> pagedQuery = _context.user_groups
            .AsNoTracking()
            .OrderBy(g => g.UserGroupId);

        if (cursor is not null)
        {
            var cursorId = int.Parse(cursor);
            pagedQuery = direction == CursorDirection.Next
                ? _context.user_groups.Where(g => g.UserGroupId > cursorId).OrderBy(g => g.UserGroupId).AsNoTracking()
                : _context.user_groups.Where(g => g.UserGroupId < cursorId).OrderByDescending(g => g.UserGroupId).AsNoTracking();
        }

        var totalCount = await _context.user_groups.CountAsync(ct);
        var pagedResult = await pagedQuery
            .ProjectToType<PermissionGroupResponse>()
            .ToCursorPagedAsync(
                pageSize,
                cursor,
                direction,
                g => g.UserGroupId.ToString(),
                ct);

        return new CursorPagedResult<PermissionGroupResponse>(
            pagedResult.Data,
            pagedResult.PageSize,
            pagedResult.NextCursor,
            pagedResult.PreviousCursor,
            totalCount);
    }
    public async Task<GeneralResponse> CreateGroup(CreateGroupRequest request, CancellationToken ct = default)
    {
        var name = (request.Name ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw new AppException("Name is required.");

        var exists = await _context.user_groups
            .AnyAsync(g => g.Name == name, ct);

        if (exists)
            throw new AppException("A group with this name already exists.");

        var group = request.Adapt<UserGroup>();
        group.Name = name;
        group.IsActive = true;

        await _context.user_groups.AddAsync(group, ct);
        await _context.SaveChangesAsync(ct);

        return new GeneralResponse("Group created successfully!");
    }
    public async Task<PermissionGroupResponse> GetGroupById(int groupId, CancellationToken ct = default)
    {
        var group = await _context.user_groups
            .AsNoTracking()
            .Where(g => g.UserGroupId == groupId)
            .ProjectToType<PermissionGroupResponse>()
            .FirstOrDefaultAsync(ct);

        if (group is null)
            throw new KeyNotFoundException("Group not found.");

        return group;
    }
    public async Task<GeneralResponse> UpdateGroup(int groupId, UpdateGroupRequest request, CancellationToken ct = default)
    {
        var group = await _context.user_groups
            .FirstOrDefaultAsync(g => g.UserGroupId == groupId, ct);

        if (group is null)
            throw new KeyNotFoundException("Group not found.");

        var name = (request.Name ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw new AppException("Name is required.");

        if (await _context.user_groups.AnyAsync(g => g.Name == name && g.UserGroupId != groupId, ct))
            throw new AppException("A group with this name already exists.");

        if (groupId == UserGroup.AdministratorsId && !request.IsActive)
            throw new AppException("The administrators group cannot be deactivated.");

        group.Name = name;
        group.Description = request.Description?.Trim();
        group.IsActive = request.IsActive;

        await _context.SaveChangesAsync(ct);

        return new GeneralResponse("Group updated successfully!");
    }
    public async Task<GeneralResponse> DeleteGroup(int groupId, CancellationToken ct = default)
    {
        var group = await _context.user_groups
            .FirstOrDefaultAsync(g => g.UserGroupId == groupId, ct);

        if (group is null)
            throw new KeyNotFoundException("Group not found.");

        if (groupId is UserGroup.AdministratorsId or UserGroup.DefaultId)
            throw new AppException("This is a built-in group and cannot be deleted.");

        var hasUsers = await _context.users
            .AsNoTracking()
            .AnyAsync(u => u.UserGroupId == groupId, ct);

        if (hasUsers)
            throw new AppException("Cannot delete group while users are assigned. Re-assign users first.");

        await using var trx = await _context.Database.BeginTransactionAsync(ct);
        try
        {
            var gpRows = await _context.user_group_permissions
                .Where(gp => gp.UserGroupId == groupId)
                .ToListAsync(ct);

            if (gpRows.Count > 0)
                _context.user_group_permissions.RemoveRange(gpRows);

            _context.user_groups.Remove(group);

            await _context.SaveChangesAsync(ct);
            await trx.CommitAsync(ct);

            return new GeneralResponse("Group deleted successfully!");
        }
        catch
        {
            await trx.RollbackAsync(ct);
            throw;
        }
    }
    public async Task<GroupPermissionsResponse> GetGroupPermissions(int groupId, CancellationToken ct = default)
    {
        var group = await _context.user_groups
            .AsNoTracking()
            .Where(g => g.UserGroupId == groupId)
            .Select(g => new { g.UserGroupId, g.Name })
            .FirstOrDefaultAsync(ct)
            ?? throw new KeyNotFoundException("Group not found.");

        var views = await (
            from pt in _context.user_permission_default_tasks.AsNoTracking()
            where pt.IsActive
            orderby pt.Category, pt.SortOrder, pt.UserPermissionDefaultTaskId
            join gp in _context.user_group_permissions
                .AsNoTracking()
                .Where(p => p.UserGroupId == groupId)
                on pt.UserPermissionDefaultTaskId equals gp.UserPermissionDefaultTaskId
                into gpj
            from gp in gpj.DefaultIfEmpty()
            select new GroupPermissionTasksResponse(
                pt.UserPermissionDefaultTaskId,
                pt.TaskName.ToLower(),
                pt.DisplayName,
                gp != null && gp.CanCreate,
                gp != null && gp.CanRead,
                gp != null && gp.CanUpdate,
                gp != null && gp.CanDelete,
                pt.Category)
        ).ToListAsync(ct);

        return new GroupPermissionsResponse(group.UserGroupId, group.Name, views);
    }
    public async Task<GeneralResponse> SetGroupPermissions(int groupId, SetPermissionsRequest request, CancellationToken ct = default)
    {
        var group = await _context.user_groups
            .Include(g => g.UserGroupPermissions)
                .ThenInclude(gp => gp.UserPermissionDefaultTask)
            .FirstOrDefaultAsync(g => g.UserGroupId == groupId, ct);

        if (group is null)
            throw new KeyNotFoundException("Group not found.");

        var reqItems = request.Permissions?.ToArray() ?? Array.Empty<SetPermissionItem>();

        foreach (var item in reqItems)
        {
            if (string.IsNullOrWhiteSpace(item.ResourceCode))
                throw new AppException("Permission item has empty ResourceCode.");
        }

        var requestedCodes = reqItems
            .Select(p => p.ResourceCode.Trim().ToLowerInvariant())
            .ToHashSet();

        var allTasks = await _context.user_permission_default_tasks
            .ToListAsync(ct);

        var resources = allTasks
            .Where(pt => requestedCodes.Contains(pt.TaskName.ToLower()))
            .ToDictionary(pt => pt.TaskName.ToLower(), pt => pt);

        var missing = requestedCodes
            .Except(resources.Keys, StringComparer.OrdinalIgnoreCase)
            .Distinct()
            .ToArray();

        if (missing.Length > 0)
            throw new AppException(
                $"Unknown permission resource codes: {string.Join(", ", missing)}");

        var incoming = new Dictionary<string, (bool C, bool R, bool U, bool D)>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var p in reqItems)
        {
            var code = p.ResourceCode.Trim().ToLowerInvariant();
            incoming.TryGetValue(code, out var flags);

            flags = p.Action switch
            {
                PermissionAction.Create => (true, flags.R, flags.U, flags.D),
                PermissionAction.Read => (flags.C, true, flags.U, flags.D),
                PermissionAction.Update => (flags.C, flags.R, true, flags.D),
                PermissionAction.Delete => (flags.C, flags.R, flags.U, true),
                _ => flags
            };

            incoming[code] = flags;
        }

        var incomingCodes = incoming.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase);

        var toRemove = group.UserGroupPermissions
            .Where(gp => !incomingCodes.Contains(gp.UserPermissionDefaultTask.TaskName))
            .ToList();

        _context.user_group_permissions.RemoveRange(toRemove);

        foreach (var (code, flags) in incoming)
        {
            var pt = resources[code];

            var gp = group.UserGroupPermissions
                .FirstOrDefault(x => x.UserPermissionDefaultTaskId == pt.UserPermissionDefaultTaskId);

            if (gp is null)
            {
                gp = new UserGroupPermission
                {
                    UserGroupId = group.UserGroupId,
                    UserPermissionDefaultTaskId = pt.UserPermissionDefaultTaskId
                };
                group.UserGroupPermissions.Add(gp);
            }

            gp.CanCreate = flags.C;
            gp.CanRead = flags.R;
            gp.CanUpdate = flags.U;
            gp.CanDelete = flags.D;

            if (!gp.CanCreate && !gp.CanRead && !gp.CanUpdate && !gp.CanDelete)
                _context.user_group_permissions.Remove(gp);
        }

        await _context.SaveChangesAsync(ct);

        return new GeneralResponse("Permissions saved successfully!");
    }
    public async Task<MyEffectivePermissionsResponse> GetMyEffectivePermissions(CancellationToken ct = default)
    {
        var userId = _userContext.CurrentUserId
            ?? throw new UnauthorizedAccessException("User not authenticated.");

        return await LoadUserEffectivePermissions(userId, ct);
    }
    public async Task<List<CategoryAccessResponse>> GetCategoryPermissions(int groupId, CancellationToken ct = default)
    {
        var groupExists = await _context.user_groups.AnyAsync(g => g.UserGroupId == groupId, ct);
        if (!groupExists)
            throw new KeyNotFoundException("Group not found.");

        var allCategories = await _context.categories
            .AsNoTracking()
            .OrderBy(c => c.ParentId)
            .ThenBy(c => c.Name)
            .Select(c => new { c.CategoryId, c.Name, c.ParentId })
            .ToListAsync(ct);

        var rows = await _context.category_group_permissions
            .AsNoTracking()
            .Where(p => p.UserGroupId == groupId)
            .Select(p => new { p.CategoryId, p.CanRead })
            .ToListAsync(ct);

        // No rows means that the group was never restricted and sees every category.
        var seesAll = groupId == UserGroup.AdministratorsId || rows.Count == 0;
        var accessSet = rows.Where(r => r.CanRead).Select(r => r.CategoryId).ToHashSet();

        return allCategories.Select(c => new CategoryAccessResponse
        {
            CategoryId = c.CategoryId,
            Name = c.Name,
            ParentId = c.ParentId,
            HasAccess = seesAll || accessSet.Contains(c.CategoryId)
        }).ToList();
    }

    public async Task<GeneralResponse> SetCategoryPermissions(int groupId, SetCategoryPermissionsRequest request, CancellationToken ct = default)
    {
        var groupExists = await _context.user_groups.AnyAsync(g => g.UserGroupId == groupId, ct);
        if (!groupExists)
            throw new KeyNotFoundException("Group not found.");

        var existing = await _context.category_group_permissions
            .Where(p => p.UserGroupId == groupId)
            .ToListAsync(ct);

        _context.category_group_permissions.RemoveRange(existing);
        await _context.SaveChangesAsync(ct);

        // One row per category, also for the ones without access. With only the allowed ones stored,
        // a group with nothing ticked would have no rows, which means access to everything.
        var allowedIds = (request.AccessibleCategoryIds ?? []).ToHashSet();
        var categoryIds = await _context.categories.Select(c => c.CategoryId).ToListAsync(ct);

        await _context.category_group_permissions.AddRangeAsync(
            categoryIds.Select(categoryId => new CategoryGroupPermission
            {
                UserGroupId = groupId,
                CategoryId = categoryId,
                CanRead = allowedIds.Contains(categoryId)
            }), ct);

        await _context.SaveChangesAsync(ct);

        return new GeneralResponse("Category permissions saved successfully!");
    }
    //Helpers
    private async Task<MyEffectivePermissionsResponse> LoadUserEffectivePermissions(int userId, CancellationToken ct)
    {
        var userGroupId = await _context.users
            .Where(u => u.UserId == userId)
            .Select(u => u.UserGroupId)
            .FirstOrDefaultAsync(ct);

        var isAdmin = userGroupId == UserGroup.AdministratorsId;

        var groupPermissions = await (
            from gp in _context.user_group_permissions.AsNoTracking()
            where gp.UserGroupId == userGroupId && gp.UserGroup.IsActive
            join pt in _context.user_permission_default_tasks.AsNoTracking()
                on gp.UserPermissionDefaultTaskId equals pt.UserPermissionDefaultTaskId
            where pt.IsActive
            select new
            {
                pt.UserPermissionDefaultTaskId,
                pt.TaskName,
                pt.DisplayName,
                pt.Category,
                gp.CanCreate,
                gp.CanRead,
                gp.CanUpdate,
                gp.CanDelete
            }
        ).ToListAsync(ct);

        var allTasks = await _context.user_permission_default_tasks
            .AsNoTracking()
            .Where(pt => pt.IsActive)
            .OrderBy(pt => pt.Category)
            .ThenBy(pt => pt.SortOrder)
            .ThenBy(pt => pt.UserPermissionDefaultTaskId)
            .ToListAsync(ct);

        var groupDict = groupPermissions
            .ToDictionary(gp => gp.UserPermissionDefaultTaskId);

        var permissionViews = allTasks.Select(pt =>
        {
            var gp = groupDict.GetValueOrDefault(pt.UserPermissionDefaultTaskId);

            return new PermissionTaskView
            {
                PermissionTaskId = pt.UserPermissionDefaultTaskId,
                ResourceCode = pt.TaskName.ToLower(),
                DisplayName = pt.DisplayName,
                CanCreate = isAdmin || (gp?.CanCreate ?? false),
                CanRead = isAdmin || (gp?.CanRead ?? false),
                CanUpdate = isAdmin || (gp?.CanUpdate ?? false),
                CanDelete = isAdmin || (gp?.CanDelete ?? false),
                Category = pt.Category,
                Source = isAdmin || gp != null ? "Group" : "None"
            };
        }).ToList();

        return new MyEffectivePermissionsResponse(permissionViews, DateTimeOffset.UtcNow);
    }
}