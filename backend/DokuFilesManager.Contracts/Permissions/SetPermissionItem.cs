using DokuFilesManager.Domain.Enums;

namespace DokuFilesManager.Contracts.Permissions;

public class SetPermissionItem
{
    public string ResourceCode { get; set; } = string.Empty;
    public PermissionAction Action { get; set; }
}