namespace DokuFilesManager.Contracts.Authentication;

public sealed class ResetPasswordResponse
{
    public bool Success { get; init; }
    public ResetPasswordResponse(bool success) => Success = success;
}