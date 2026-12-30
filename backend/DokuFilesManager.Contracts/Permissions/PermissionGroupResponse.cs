namespace DokuFilesManager.Contracts.Permissions;

public class PermissionGroupResponse
{
    public int UserGroupId { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public bool IsActive { get; set; }
}
