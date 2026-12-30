namespace DokuFilesManager.Contracts.Permissions;

public class UpdateGroupRequest
{
    public string Name { get; set; }
    public bool IsActive { get; set; }
    public string? Description { get; set; }
}
