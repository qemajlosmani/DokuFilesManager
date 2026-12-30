using DokuFilesManager.Domain.Enums;

namespace DokuFilesManager.Contracts.Users;

public class UserResponse
{
    public int UserId { get; set; }
    public string Email { get; set; } = default!;
    public string? DisplayName { get; set; }
    public UserStatus Status { get; set; }
    public bool MfaEnabled { get; set; }
    public int FailedLoginCount { get; set; }
    public int GroupId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTimeOffset? LockedUntil { get; set; }
    public DateTime? ModifiedAt { get; set; }
    public UserGroupResponse Group { get; set; } = new();

}
