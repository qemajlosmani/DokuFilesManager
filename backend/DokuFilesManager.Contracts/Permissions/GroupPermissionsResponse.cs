namespace DokuFilesManager.Contracts.Permissions;

public class GroupPermissionsResponse
{
    public int UserGroupId { get; set; }
    public string Name { get; set; } = string.Empty;
    public IReadOnlyList<GroupPermissionTasksResponse> Permissions { get; set; }

    public GroupPermissionsResponse(
        int userGroupId,
        string name,
        IReadOnlyList<GroupPermissionTasksResponse> permissions)
    {
        UserGroupId = userGroupId;
        Name = name;
        Permissions = permissions;
    }
}