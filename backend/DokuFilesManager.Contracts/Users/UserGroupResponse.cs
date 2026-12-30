namespace DokuFilesManager.Contracts.Users;

public class UserGroupResponse
{
    public int GroupId { get; set; }
    public string GroupName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTimeOffset AssignedAt { get; set; }
}