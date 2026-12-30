namespace DokuFilesManager.Contracts.Users;

public class UpdateUserResponse
{
    public int UserId { get; set; }
    public string Email { get; set; } = default!;
    public string? DisplayName { get; set; }
    public string Status { get; set; } = default!;
    public DateTimeOffset? LockedUntilUtc { get; set; }
    public DateTime? ModifiedAt { get; set; }
    public bool MfaEnabled { get; set; }
    public int GroupId { get; set; }
    public string Message { get; set; } = default!;
}