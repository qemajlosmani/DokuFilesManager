namespace DokuFilesManager.Contracts.Email;

public class SendFileEmailRequest
{
    public List<string> To { get; set; } = new();
    public List<string>? Cc { get; set; }
    public List<string>? Bcc { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string? Message { get; set; }
}