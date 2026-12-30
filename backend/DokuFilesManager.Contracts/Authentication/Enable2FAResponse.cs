namespace DokuFilesManager.Contracts.Authentication;

public class Enable2FAResponse
{
    public string SecretKey { get; set; }
    public string QrCodeUri { get; set; }
}
