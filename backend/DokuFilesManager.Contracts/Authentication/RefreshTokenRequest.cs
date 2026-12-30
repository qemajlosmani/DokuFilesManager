namespace DokuFilesManager.Contracts.Authentication;

public sealed class RefreshTokenRequest
{
    public string RefreshToken { get; init; } = default!;
    public RefreshTokenRequest(string refreshToken) => RefreshToken = refreshToken;
}
