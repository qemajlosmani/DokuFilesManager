namespace DokuFilesManager.Application.Abstraction;

public interface ITokenService
{
    (string AccessToken, DateTime ExpiresAtUtc)
        CreateAccessToken(int UserId, string email);

    (string AccessToken, DateTime ExpiresAtUtc)
        CreateAccessToken(int UserId, string email, IReadOnlyDictionary<string, string>? extraClaims);

    (string AccessToken, DateTime ExpiresAtUtc) CreateAccessToken(int userId, string email, IReadOnlyDictionary<string, string>? extraClaims, TimeSpan customExpiry);

    Task<string> IssueRefreshTokenAsync(int UserId, TimeSpan lifetime, CancellationToken ct = default);
    Task<(string AccessToken, string RefreshToken, DateTime ExpiresAtUtc)> RefreshAsync(string refreshToken, IReadOnlyDictionary<string, string>? extraClaims = null, CancellationToken ct = default);

    Task RevokeRefreshToken(string refreshToken, CancellationToken ct = default);
    Task RevokeAllRefreshTokensForUser(int userId, CancellationToken ct = default);
}