namespace DokuFilesManager.Contracts.Users;

public class ResendActivationResponse
{
    public string Email { get; set; } = default!;
    public string Message { get; set; } = default!;
    public DateTime SentAt { get; set; }
}
