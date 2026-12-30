namespace DokuFilesManager.Contracts.Authentication;

public sealed class RequestPasswordResetRequest
{
    public string? Email { get; init; }
    public RequestPasswordResetRequest(string? email) => Email = email;
}
