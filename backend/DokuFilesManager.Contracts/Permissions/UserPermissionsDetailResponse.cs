namespace DokuFilesManager.Contracts.Permissions;

public class UserPermissionsDetailResponse
{
    public int UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public List<PermissionTaskView> Permissions { get; set; } = new();
}