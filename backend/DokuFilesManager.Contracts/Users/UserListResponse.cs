using DokuFilesManager.Domain.Enums;

namespace DokuFilesManager.Contracts.Users;

public class UserListResponse
{
    public int UserId { get; set; }
    public string Email { get; set; } = default!;
    public string? DisplayName { get; set; }
    public int GroupId { get; set; }
    public DateTimeOffset? LockedUntil { get; set; }
    public bool MfaEnabled { get; set; }
    public UserStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ModifiedAt { get; set; }
}