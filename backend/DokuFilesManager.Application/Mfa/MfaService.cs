using OtpNet;

namespace DokuFilesManager.Application.Mfa;

public interface IMfaService
{
    string GenerateSecret();
    string GenerateQrCodeUri(string secretKey, string email, string appName);
    bool VerifyCode(string secretKey, string userInputCode);
}
public class MfaService : IMfaService
{
    public string GenerateSecret()
    {
        var key = KeyGeneration.GenerateRandomKey(20);
        return Base32Encoding.ToString(key);
    }
    public string GenerateQrCodeUri(string secretKey, string email, string appName)
    {
        return $"otpauth://totp/{appName}:{email}?secret={secretKey}&issuer={appName}";
    }

    public bool VerifyCode(string secretKey, string userInputCode)
    {
        if (string.IsNullOrWhiteSpace(secretKey) || string.IsNullOrWhiteSpace(userInputCode))
            return false;

        var keyBytes = Base32Encoding.ToBytes(secretKey);

        var totp = new Totp(keyBytes);

        return totp.VerifyTotp(userInputCode.Trim(), out _, new VerificationWindow(previous: 1, future: 1));
    }

}