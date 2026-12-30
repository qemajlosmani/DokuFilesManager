namespace DokuFilesManager.Contracts.Permissions;

public class CreateGroupRequest
{
    public string Name { get; set; }
    public string Description { get; set; } = null;
}
