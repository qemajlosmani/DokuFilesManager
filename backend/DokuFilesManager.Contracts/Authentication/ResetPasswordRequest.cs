namespace DokuFilesManager.Contracts.Authentication;

public sealed class ResetPasswordRequest
{
    public string? Token { get; init; }
    public string? Email { get; init; }
    public string? NewPassword { get; init; }

    public ResetPasswordRequest(string? token, string? email, string? newPassword)
    {
        Token = token;
        Email = email;
        NewPassword = newPassword;
    }
}
