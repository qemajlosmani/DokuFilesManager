using DokuFilesManager.Contracts.Common;
using DokuFilesManager.Contracts.Permissions;
using DokuFilesManager.Domain.Enums;

namespace DokuFilesManager.Application.Abstraction;

public interface IPermissionsService
{
    Task<CursorPagedResult<PermissionGroupResponse>> GetGroups(int pageSize = 50, string? cursor = null, CursorDirection direction = CursorDirection.Next, CancellationToken ct = default);
    Task<GeneralResponse> CreateGroup(CreateGroupRequest request, CancellationToken ct = default);
    Task<GeneralResponse> UpdateGroup(int groupId, UpdateGroupRequest request, CancellationToken ct = default);
    Task<GroupPermissionsResponse> GetGroupPermissions(int groupId, CancellationToken ct = default);
    Task<GeneralResponse> SetGroupPermissions(int groupId, SetPermissionsRequest request, CancellationToken ct = default);
    Task<PermissionGroupResponse> GetGroupById(int groupId, CancellationToken ct = default);
    Task<MyEffectivePermissionsResponse> GetMyEffectivePermissions(CancellationToken ct = default);
    Task<GeneralResponse> DeleteGroup(int groupId, CancellationToken ct = default);

    // ── Category-level access control ────────────────────────────────────────
    Task<List<CategoryAccessResponse>> GetCategoryPermissions(int groupId, CancellationToken ct = default);
    Task<GeneralResponse> SetCategoryPermissions(int groupId, SetCategoryPermissionsRequest request, CancellationToken ct = default);
}
