namespace DokuFilesManager.Contracts.Users;

public class CreateUserResponse
{
    public int UserId { get; set; }
    public string Email { get; set; } = default!;
    public string? DisplayName { get; set; }
    public string Message { get; set; } = default!;
    public bool EmailSent { get; set; }
    public DateTime CreatedAt { get; set; }
}
