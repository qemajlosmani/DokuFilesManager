namespace DokuFilesManager.Contracts.Permissions;

public class SetPermissionsRequest
{
    public IEnumerable<SetPermissionItem> Permissions { get; set; }
}
