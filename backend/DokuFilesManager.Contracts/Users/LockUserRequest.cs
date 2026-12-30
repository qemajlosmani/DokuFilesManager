namespace DokuFilesManager.Contracts.Users;

public class LockUserRequest
{
    public DateTimeOffset? LockUntil { get; set; }
    public string? Reason { get; set; }
}
