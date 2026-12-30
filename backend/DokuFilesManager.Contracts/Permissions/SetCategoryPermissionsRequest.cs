namespace DokuFilesManager.Contracts.Permissions;

public class SetCategoryPermissionsRequest
{
    public List<int> AccessibleCategoryIds { get; set; } = new();
}
