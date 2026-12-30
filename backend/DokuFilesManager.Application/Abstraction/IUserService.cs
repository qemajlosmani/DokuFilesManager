using DokuFilesManager.Contracts.Common;
using DokuFilesManager.Contracts.Users;
using DokuFilesManager.Domain.Enums;

namespace DokuFilesManager.Application.Abstraction;

public interface IUserService
{
    Task<CreateUserResponse> CreateUser(CreateUserRequest request, string origin, CancellationToken cancellationToken = default);
    Task<ActivateUserResponse> ActivateUser(ActivateUserRequest request, CancellationToken cancellationToken = default);
    Task<ResendActivationResponse> ResendActivationEmail(ResendActivationRequest request, CancellationToken cancellationToken = default);
    Task<UserResponse> GetUserById(int userId, CancellationToken cancellationToken = default);
    Task<UserResponse> GetUserByEmail(string email, CancellationToken cancellationToken = default);
    Task<UpdateUserResponse> UpdateUser(int userId, UpdateUserRequest request, CancellationToken ct = default);
    Task<CursorPagedResult<UserListResponse>> GetAllUsers(int pageSize = 50, string? cursor = null, CursorDirection direction = CursorDirection.Next, string? search = null, string? status = null, CancellationToken ct = default);
    Task<UserResponse> UpdateProfile(int userId, UpdateProfileRequest request, CancellationToken ct = default);
    Task<GeneralResponse> ChangePassword(int userId, ChangePasswordRequest request, CancellationToken ct = default);

    // ── Account access control ──────────────────────────────────────────────
    Task<GeneralResponse> LockUser(int userId, LockUserRequest request, CancellationToken ct = default);
    Task<GeneralResponse> UnlockUser(int userId, CancellationToken ct = default);
    Task<GeneralResponse> DeleteUser(int userId, CancellationToken ct = default);
    Task<ResendActivationResponse> ResendActivationById(int userId, CancellationToken ct = default);

    Task<MfaSetupResponse> SetupMfa(int userId, CancellationToken ct = default);
    Task<GeneralResponse> EnableMfa(int userId, string totpCode, CancellationToken ct = default);
    Task<GeneralResponse> DisableMfa(int userId, string password, CancellationToken ct = default);
    Task<GeneralResponse> AdminDisableMfa(int userId, CancellationToken ct = default);
}
