using DokuFilesManager.Contracts.Authentication;
using DokuFilesManager.Contracts.Common;

namespace DokuFilesManager.Application.Abstraction;

public interface IAuthenticationService
{
    Task<LoginResponse> Login(LoginRequest request, CancellationToken ct = default);
    Task Logout(CancellationToken ct = default);
    Task<GeneralResponse> RequestPasswordReset(RequestPasswordResetRequest request, CancellationToken ct = default);
    Task<ResetPasswordResponse> ResetPassword(ResetPasswordRequest request, CancellationToken ct = default);
    Task<RefreshTokenResponse> RefreshToken(CancellationToken ct = default);
}
