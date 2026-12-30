namespace DokuFilesManager.Contracts.Authentication;

public sealed class RequestPasswordResetResponse
{
    public DateTime? ExpiresAt { get; init; }
    public RequestPasswordResetResponse(DateTime? expiresAt) => ExpiresAt = expiresAt;
}
