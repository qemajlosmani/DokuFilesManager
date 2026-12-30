namespace DokuFilesManager.Domain.Enums;

public enum TokenPurpose
{
    Activation = 1,
    PasswordReset = 2,
    EmailChange = 3,
    MfaChallenge = 4
}