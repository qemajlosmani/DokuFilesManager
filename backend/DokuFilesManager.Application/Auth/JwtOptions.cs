namespace DokuFilesManager.Application.Auth;

public class JwtOptions
{
    public string Issuer { get; set; } = "DokuFilesManager";
    public string Audience { get; set; } = "DokuFilesManager.API";
    public string SigningKey { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 30;
    public int RefreshTokenDays { get; set; } = 30;
    public string? ActivationBaseUrl { get; set; }
    public int ScannerTokenHours { get; set; } = 12;
}