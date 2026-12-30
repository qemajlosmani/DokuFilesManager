namespace DokuFilesManager.Contracts.Authentication;

public sealed class LoginResponse
{
    public int userId { get; init; }
    public bool RequiresMfa { get; init; }
    public string? MfaTicket { get; init; }
    public DateTimeOffset? MfaExpiresAt { get; init; }
    public string? AccessToken { get; init; }
    public DateTimeOffset? ExpiresAt { get; init; }
    public string? DisplayName { get; init; }
    public string? Email { get; init; }

    public LoginResponse(int userId, bool RequiresMfa, string? MfaTicket, DateTimeOffset? MfaExpiresAt, string? AccessToken, DateTimeOffset? ExpiresAt, string? DisplayName, string? Email)
    {
        this.userId = userId;
        this.RequiresMfa = RequiresMfa;
        this.MfaTicket = MfaTicket;
        this.MfaExpiresAt = MfaExpiresAt;
        this.AccessToken = AccessToken;
        this.ExpiresAt = ExpiresAt;
        this.DisplayName = DisplayName;
        this.Email = Email;
    }
}