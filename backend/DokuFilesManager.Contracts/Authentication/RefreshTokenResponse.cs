namespace DokuFilesManager.Contracts.Authentication;

public sealed class RefreshTokenResponse
{
    public string AccessToken { get; init; } = default!;
    public DateTime ExpiresAt { get; init; }

    public RefreshTokenResponse(string accessToken, DateTime expiresAt)
    {
        AccessToken = accessToken;
        ExpiresAt = expiresAt;
    }
}
