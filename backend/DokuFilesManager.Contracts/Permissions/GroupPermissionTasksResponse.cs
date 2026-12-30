namespace DokuFilesManager.Contracts.Permissions;

public class GroupPermissionTasksResponse
{
    public int UserPermissionDefaultTaskId { get; set; }
    public string TaskName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public bool CanCreate { get; set; }
    public bool CanRead { get; set; }
    public bool CanUpdate { get; set; }
    public bool CanDelete { get; set; }
    public string Category { get; set; } = string.Empty;

    public GroupPermissionTasksResponse(
        int userPermissionDefaultTaskId,
        string taskName,
        string displayName,
        bool canCreate,
        bool canRead,
        bool canUpdate,
        bool canDelete,
        string category)
    {
        UserPermissionDefaultTaskId = userPermissionDefaultTaskId;
        TaskName = taskName;
        DisplayName = displayName;
        CanCreate = canCreate;
        CanRead = canRead;
        CanUpdate = canUpdate;
        CanDelete = canDelete;
        Category = category;
    }
}