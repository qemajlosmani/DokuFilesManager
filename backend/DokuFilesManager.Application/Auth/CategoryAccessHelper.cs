using DokuFilesManager.Application.Extensions;
using DokuFilesManager.Domain.Entities.Users;
using DokuFilesManager.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DokuFilesManager.Application.Auth;

public interface ICategoryAccessHelper
{
    /// <summary>The category ids the current user may read, or null when every category is allowed.</summary>
    Task<HashSet<int>?> GetAllowedCategoryIds(CancellationToken ct = default);
    Task<bool> CanAccessCategory(int categoryId, CancellationToken ct = default);

    /// <summary>Adds the permission rows for a new category. The caller saves.</summary>
    Task AddPermissionsForNewCategory(int categoryId, int? parentId, CancellationToken ct = default);
}

public class CategoryAccessHelper : ICategoryAccessHelper
{
    private readonly DataContext _context;
    private readonly IUserContext _userContext;

    private bool _loaded;
    private HashSet<int>? _allowed;

    public CategoryAccessHelper(DataContext context, IUserContext userContext)
    {
        _context = context;
        _userContext = userContext;
    }

    public async Task<HashSet<int>?> GetAllowedCategoryIds(CancellationToken ct = default)
    {
        if (_loaded) return _allowed;

        _allowed = await LoadAllowedCategoryIds(ct);
        _loaded = true;
        return _allowed;
    }

    public async Task<bool> CanAccessCategory(int categoryId, CancellationToken ct = default)
    {
        var allowed = await GetAllowedCategoryIds(ct);
        return allowed is null || allowed.Contains(categoryId);
    }

    public async Task AddPermissionsForNewCategory(int categoryId, int? parentId, CancellationToken ct = default)
    {
        var rows = await _context.category_group_permissions.AsNoTracking().ToListAsync(ct);
        var otherCategories = await _context.categories.CountAsync(c => c.CategoryId != categoryId, ct);
        var ownGroupId = await GetCurrentGroupId(ct);

        // A group without rows sees everything, so adding one row would hide all other categories from it.
        foreach (var group in rows.GroupBy(r => r.UserGroupId))
        {
            // A subcategory follows its parent. A new top-level category is only visible to
            // groups that already see everything, and to the group of the person who created it.
            var canRead = group.Key == ownGroupId || (parentId is null
                ? group.Count(r => r.CanRead) >= otherCategories
                : group.Any(r => r.CategoryId == parentId && r.CanRead));

            _context.category_group_permissions.Add(new CategoryGroupPermission
            {
                UserGroupId = group.Key,
                CategoryId = categoryId,
                CanRead = canRead
            });
        }

        _loaded = false;
    }

    private async Task<HashSet<int>?> LoadAllowedCategoryIds(CancellationToken ct)
    {
        var groupId = await GetCurrentGroupId(ct);
        if (groupId is null) return [];
        if (groupId == UserGroup.AdministratorsId) return null;

        var rows = await _context.category_group_permissions
            .AsNoTracking()
            .Where(p => p.UserGroupId == groupId)
            .Select(p => new { p.CategoryId, p.CanRead })
            .ToListAsync(ct);

        return rows.Count == 0
            ? null
            : rows.Where(r => r.CanRead).Select(r => r.CategoryId).ToHashSet();
    }

    private async Task<int?> GetCurrentGroupId(CancellationToken ct)
    {
        var userId = _userContext.CurrentUserId;
        if (userId is null) return null;

        return await _context.users
            .Where(u => u.UserId == userId)
            .Select(u => (int?)u.UserGroupId)
            .FirstOrDefaultAsync(ct);
    }
}
