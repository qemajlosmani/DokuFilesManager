namespace DokuFilesManager.Contracts.Email;

public class EmailOptions
{
    public const string SectionName = "Email";

    public bool Enabled { get; set; } = true;

    public string SmtpHost { get; set; } = "smtp.gmail.com";

    public int SmtpPort { get; set; } = 587;

    public bool UseSsl { get; set; } = true;

    public string FromEmail { get; set; } = default!;

    public string FromName { get; set; } = "Doku Files Manager";

    public string? Username { get; set; }

    public string? Password { get; set; }

    public string? ActivationBaseUrl { get; set; }

    public string? PasswordResetBaseUrl { get; set; }
}