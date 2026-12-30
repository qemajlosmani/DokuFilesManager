namespace DokuFilesManager.Contracts.Users;

public class ActivateUserResponse
{
    public int UserId { get; set; }
    public string Email { get; set; } = default!;
    public string Message { get; set; } = default!;
    public DateTime ActivatedAt { get; set; }
}