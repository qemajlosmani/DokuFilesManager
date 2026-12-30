namespace DokuFilesManager.Contracts.Permissions;

public class PermissionTaskView
{
    public int PermissionTaskId { get; set; }
    public string ResourceCode { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public bool CanCreate { get; set; }
    public bool CanRead { get; set; }
    public bool CanUpdate { get; set; }
    public bool CanDelete { get; set; }
    public string Category { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
}