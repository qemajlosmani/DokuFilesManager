namespace DokuFilesManager.Contracts.Users;

public record MfaSetupResponse(string SecretKey, string QrCodeUri);
public record EnableMfaRequest(string TotpCode);
public record DisableMfaRequest(string Password);
