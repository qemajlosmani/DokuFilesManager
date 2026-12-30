namespace DokuFilesManager.Contracts.Authentication;

public sealed class LoginRequest
{
    public string Email { get; init; } = default!;
    public string Password { get; init; } = default!;
    public string? mfaCode { get; init; }

    public LoginRequest(string email, string password, string? mfaCode)
    {
        Email = email;
        Password = password;
        this.mfaCode = mfaCode;
    }
}