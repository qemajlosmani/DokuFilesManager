using DokuFilesManager.Application.Abstraction;
using DokuFilesManager.Application.Email;
using DokuFilesManager.Application.Extensions;
using DokuFilesManager.Application.Mfa;
using DokuFilesManager.Contracts.Common;
using DokuFilesManager.Contracts.Exceptions;
using DokuFilesManager.Contracts.Users;
using DokuFilesManager.Domain.Entities.Users;
using DokuFilesManager.Domain.Enums;
using DokuFilesManager.Infrastructure.Persistence;
using DokuFilesManager.Infrastructure.Security;
using Mapster;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Security.Claims;

namespace DokuFilesManager.Application.Services;

public sealed class UserService : IUserService
{
    private readonly DataContext _context;
    private readonly IEmailService _emailService;
    private readonly ILogger<UserService> _logger;
    private readonly PasswordHasher<User> _hasher = new();
    private readonly IHttpContextAccessor _http;
    private readonly IMfaService _mfa;
    private readonly ITokenService _tokens;
    private readonly IConfiguration _config;

    public UserService(DataContext context, IEmailService emailService, ILogger<UserService> logger, IHttpContextAccessor http, IMfaService mfa,
        ITokenService tokens, IConfiguration config)
    {
        _context = context;
        _emailService = emailService;
        _logger = logger;
        _http = http;
        _mfa = mfa;
        _tokens = tokens;
        _config = config;
    }

    public async Task<ActivateUserResponse> ActivateUser(ActivateUserRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Token))
            throw new AppException("Activation token is required");

        if (string.IsNullOrWhiteSpace(request.Password))
            throw new AppException("Password is required");

        if (request.Password != request.ConfirmPassword)
            throw new AppException("Password and confirm password do not match");

        if (string.IsNullOrWhiteSpace(request.DisplayName))
            throw new AppException("Please enter your name!");

        if (!PasswordPolicy.IsValid(request.Password))
            throw new AppException("Password must have at least 12 characters with upper and lower case letters, a digit and a symbol.");

        var raw = (request.Token ?? string.Empty).Trim().Replace(' ', '+');
        var normalized = Uri.UnescapeDataString(raw);
        var hash = TokenHelper.Sha256Hex(normalized);

        var verificationToken = await _context.Set<VerificationToken>()
            .Include(vt => vt.User)
            .FirstOrDefaultAsync(
                vt => vt.TokenHash == hash
                   && vt.Purpose == TokenPurpose.Activation
                   && !vt.Revoked
                   && vt.ConsumedAt == null,
                cancellationToken);

        if (verificationToken == null)
        {
            _logger.LogWarning("Invalid or already used activation token");
            throw new AppException("Invalid or expired activation token");
        }

        if (verificationToken.ExpiresAt < DateTime.UtcNow)
        {
            _logger.LogWarning("Activation token expired for user: {UserId}", verificationToken.UserId);
            throw new AppException("Activation token has expired");
        }

        var user = verificationToken.User;

        if (user.Status == UserStatus.Deleted)
            throw new AppException("Invalid or expired activation token");

        if (user.Status == UserStatus.Active)
        {
            _logger.LogWarning("User already activated: {UserId}", user.UserId);
            throw new AppException("User account is already activated");
        }

        user.Password = _hasher.HashPassword(user, request.Password!);
        user.Status = UserStatus.Active;
        user.DisplayName = request.DisplayName.Trim();
        verificationToken.ConsumedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("User activated successfully: {UserId}", user.UserId);

        return new ActivateUserResponse
        {
            UserId = user.UserId,
            Email = user.Email,
            Message = "Account activated successfully. You can now log in with your password.",
            ActivatedAt = DateTime.UtcNow
        };
    }
    public async Task<CreateUserResponse> CreateUser(CreateUserRequest request, string origin, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
            throw new AppException("Email is required");

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var existingUser = await _context.users
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, ct);

        if (existingUser is { Status: UserStatus.Deleted })
        {
            // Inviting a deleted user again starts a fresh account under the same email.
            existingUser.Status = UserStatus.Suspended;
            existingUser.Password = null;
            existingUser.MfaEnabled = false;
            existingUser.MfaSecret = null;
            existingUser.LockedUntil = null;
            existingUser.FailedLoginCount = 0;
            existingUser.UserGroupId = UserGroup.DefaultId;
        }
        else if (existingUser != null)
        {
            _logger.LogWarning("Registration attempt for existing email: {Email}", normalizedEmail);
            throw new AppException($"User with email {request.Email} already exists");
        }

        var user = existingUser ?? new User
        {
            Email = normalizedEmail,
            Status = UserStatus.Suspended,
            MfaEnabled = false,
            FailedLoginCount = 0,
            UserGroupId = UserGroup.DefaultId
        };

        if (existingUser is null)
            await _context.users.AddAsync(user, ct);

        await _context.SaveChangesAsync(ct);

        _logger.LogInformation("User created with ID: {UserId}", user.UserId);

        var emailSent = await SendActivationForUser(user, origin, ct);

        var response = user.Adapt<CreateUserResponse>();
        response.EmailSent = emailSent;
        response.Message = emailSent
            ? "Invitation sent. The user sets their own password with the link in the email."
            : "The user was created, but the activation email could not be sent. Check the email settings, then use \"Resend invite\".";

        return response;
    }
    public async Task<CursorPagedResult<UserListResponse>> GetAllUsers(
        int pageSize = 50,
        string? cursor = null,
        CursorDirection direction = CursorDirection.Next,
        string? search = null,
        string? status = null,
        CancellationToken ct = default)
    {
        IQueryable<User> baseQuery = _context.users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchLower = search.Trim().ToLowerInvariant();
            baseQuery = baseQuery.Where(u =>
                u.Email.ToLower().Contains(searchLower) ||
                (u.DisplayName != null && u.DisplayName.ToLower().Contains(searchLower)));
        }

        if (!string.IsNullOrWhiteSpace(status) &&
            Enum.TryParse<UserStatus>(status, ignoreCase: true, out var userStatus))
        {
            baseQuery = baseQuery.Where(u => u.Status == userStatus);
        }

        var totalCount = await baseQuery.CountAsync(ct);

        IQueryable<User> pagedQuery = baseQuery.OrderBy(u => u.UserId);

        if (cursor is not null)
        {
            var cursorId = int.Parse(cursor);
            pagedQuery = direction == CursorDirection.Next
                ? baseQuery.Where(u => u.UserId > cursorId).OrderBy(u => u.UserId)
                : baseQuery.Where(u => u.UserId < cursorId).OrderByDescending(u => u.UserId);
        }

        var pagedResult = await pagedQuery
            .Select(u => new UserListResponse
            {
                UserId = u.UserId,
                Email = u.Email,
                DisplayName = u.DisplayName,
                Status = u.Status,
                GroupId = u.UserGroupId,
                LockedUntil = u.LockedUntil,
                MfaEnabled = u.MfaEnabled,
                CreatedAt = u.created_at,
                ModifiedAt = u.modified_at
            })
            .ToCursorPagedAsync(pageSize, cursor, direction, u => u.UserId.ToString(), ct);

        return new CursorPagedResult<UserListResponse>(
            pagedResult.Data,
            pagedResult.PageSize,
            pagedResult.NextCursor,
            pagedResult.PreviousCursor,
            totalCount);
    }
    public async Task<UserResponse> GetUserByEmail(string email, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();

        var user = await _context.users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

        if (user == null)
        {
            _logger.LogWarning("User not found: {Email}", normalizedEmail);
            throw new KeyNotFoundException($"User with email {email} not found");
        }

        return user.Adapt<UserResponse>();
    }
    public async Task<UserResponse> GetUserById(int userId, CancellationToken cancellationToken = default)
    {
        var user = await _context.users
            .AsNoTracking()
            .Where(u => u.UserId == userId)
            .Select(u => new UserResponse
            {
                UserId = u.UserId,
                Email = u.Email,
                DisplayName = u.DisplayName,
                Status = u.Status,
                MfaEnabled = u.MfaEnabled,
                CreatedAt = u.created_at,
                ModifiedAt = u.modified_at,
                GroupId = u.UserGroupId,
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (user == null)
        {
            _logger.LogWarning("User not found: {UserId}", userId);
            throw new KeyNotFoundException($"User with ID {userId} not found.");
        }

        return user;
    }
    public async Task<ResendActivationResponse> ResendActivationEmail(ResendActivationRequest request, CancellationToken cancellationToken = default)
    {
        // Anyone may call this, so the answer never shows whether the account exists.
        var answer = new ResendActivationResponse
        {
            Email = request.Email,
            Message = "If the email exists and is not activated, a new activation link will be sent.",
            SentAt = DateTime.UtcNow
        };

        var origin = WebOrigin.Configured(_config);
        if (origin is null)
        {
            _logger.LogWarning("Activation email not sent: App__PublicBaseUrl is not set. Set it to the address of the web app, for example https://doku.example.com.");
            return answer;
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var user = await _context.users
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

        if (user is not null && IsWaitingForActivation(user))
            await SendActivationForUser(user, origin, cancellationToken);

        return answer;
    }
    public async Task<ResendActivationResponse> ResendActivationById(int userId, CancellationToken ct = default)
    {
        var user = await _context.users
            .FirstOrDefaultAsync(u => u.UserId == userId, ct)
            ?? throw new KeyNotFoundException($"User with ID {userId} not found.");

        EnsureWaitingForActivation(user);

        var origin = WebOrigin.ForSignedInUser(_http.HttpContext?.Request, _config);

        if (!await SendActivationForUser(user, origin, ct))
            throw new AppException("The activation email could not be sent. Check the email settings.");

        return ToResendResponse(user, true);
    }
    public async Task<GeneralResponse> LockUser(int userId, LockUserRequest request, CancellationToken ct = default)
    {
        var http = _http.HttpContext ?? throw new AppException("No HttpContext");
        var currentUserIdClaim = http.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                                 ?? http.User.FindFirst("sub")?.Value;

        if (int.TryParse(currentUserIdClaim, out var currentUserId) && currentUserId == userId)
            throw new AppException("You cannot lock your own account.");

        var user = await _context.users.FirstOrDefaultAsync(u => u.UserId == userId, ct)
            ?? throw new KeyNotFoundException($"User with ID {userId} not found.");

        await EnsureMayManage(user, null, ct);

        if (request.LockUntil <= DateTimeOffset.UtcNow)
            throw new AppException("The lock date must be in the future.");

        user.LockedUntil = request.LockUntil
            ?? new DateTimeOffset(9999, 12, 31, 23, 59, 59, TimeSpan.Zero);

        var activeTokens = await _context.refresh_tokens
            .Where(t => t.UserId == userId && !t.Revoked && t.ExpiresAt > DateTime.UtcNow)
            .ToListAsync(ct);

        foreach (var t in activeTokens)
            t.Revoked = true;

        await _context.SaveChangesAsync(ct);

        _logger.LogInformation("User {UserId} locked until {Until}", userId, user.LockedUntil);

        return new GeneralResponse("Account locked successfully.");
    }
    public async Task<GeneralResponse> UnlockUser(int userId, CancellationToken ct = default)
    {
        var user = await _context.users.FirstOrDefaultAsync(u => u.UserId == userId, ct)
            ?? throw new KeyNotFoundException($"User with ID {userId} not found.");

        await EnsureMayManage(user, null, ct);

        user.LockedUntil = null;
        user.FailedLoginCount = 0;

        await _context.SaveChangesAsync(ct);

        _logger.LogInformation("User {UserId} unlocked", userId);

        return new GeneralResponse("Account unlocked successfully.");
    }
    public async Task<GeneralResponse> DeleteUser(int userId, CancellationToken ct = default)
    {
        var http = _http.HttpContext ?? throw new AppException("No HttpContext");
        var currentUserIdClaim = http.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                                 ?? http.User.FindFirst("sub")?.Value;

        if (int.TryParse(currentUserIdClaim, out var currentUserId) && currentUserId == userId)
            throw new AppException("You cannot delete your own account.");

        var user = await _context.users.FirstOrDefaultAsync(u => u.UserId == userId, ct)
            ?? throw new KeyNotFoundException($"User with ID {userId} not found.");

        await EnsureMayManage(user, null, ct);

        user.Status = UserStatus.Deleted;

        var activeTokens = await _context.refresh_tokens
            .Where(t => t.UserId == userId && !t.Revoked)
            .ToListAsync(ct);
        foreach (var t in activeTokens)
            t.Revoked = true;

        await _context.SaveChangesAsync(ct);
        return new GeneralResponse("User deleted successfully.");
    }
    public async Task<UpdateUserResponse> UpdateUser(int userId, UpdateUserRequest request, CancellationToken ct = default)
    {
        var http = _http.HttpContext ?? throw new AppException("No HttpContext");

        var userIdClaim = http.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                          ?? http.User.FindFirst("sub")?.Value
                          ?? http.User.FindFirst("userId")?.Value;

        if (!int.TryParse(userIdClaim, out var currentUserId))
            throw new UnauthorizedAccessException("Invalid authentication token");

        var user = await _context.users.FirstOrDefaultAsync(u => u.UserId == userId, ct)
            ?? throw new KeyNotFoundException($"User with ID {userId} not found");

        await EnsureMayManage(user, request.GroupId, ct);

        if (currentUserId == userId && request.GroupId != null && request.GroupId != user.UserGroupId)
            throw new AppException("You cannot change your own group. Please ask another administrator.");

        if (request.Status == nameof(UserStatus.Active) && user.Status != UserStatus.Active && string.IsNullOrEmpty(user.Password))
            throw new AppException("This user has not set a password yet. Use \"Resend invite\" instead.");

        if (currentUserId == userId && request.Status != null && request.Status != UserStatus.Active.ToString())
            throw new AppException("You cannot deactivate your own account. Please contact an administrator.");

        var config = new TypeAdapterConfig();
        config.NewConfig<UpdateUserRequest, User>()
            .IgnoreNullValues(true)
            .Ignore(dest => dest.UserId)
            .Ignore(dest => dest.Email)
            .Ignore(dest => dest.Password)
            .Ignore(dest => dest.MfaEnabled)
            .Ignore(dest => dest.MfaSecret)
            .Ignore(dest => dest.RefreshTokens)
            .Ignore(dest => dest.VerificationTokens)
            .Ignore(dest => dest.FailedLoginCount)
            .Ignore(dest => dest.UserGroupId)
            .Ignore(dest => dest.created_at)
            .Ignore(dest => dest.modified_at)
            .Ignore(dest => dest.version);

        request.Adapt(user, config);

        if (!string.IsNullOrWhiteSpace(user.DisplayName))
            user.DisplayName = user.DisplayName.Trim();

        if (request.GroupId != null)
        {
            var groupExists = await _context.user_groups
                .AnyAsync(g => g.UserGroupId == request.GroupId && g.IsActive, ct);

            if (!groupExists)
                throw new AppException($"Group with ID {request.GroupId} does not exist or is not active.");

            user.UserGroupId = request.GroupId.Value;
        }

        await _context.SaveChangesAsync(ct);

        var response = user.Adapt<UpdateUserResponse>();
        response.Message = "User profile updated successfully";
        response.GroupId = user.UserGroupId;

        return response;
    }
    public async Task<UserResponse> UpdateProfile(int userId, UpdateProfileRequest request, CancellationToken ct = default)
    {
        var user = await _context.users
            .FirstOrDefaultAsync(u => u.UserId == userId, ct)
            ?? throw new KeyNotFoundException("User not found.");

        if (!string.IsNullOrWhiteSpace(request.DisplayName))
            user.DisplayName = request.DisplayName.Trim();

        await _context.SaveChangesAsync(ct);

        return new UserResponse
        {
            UserId = user.UserId,
            Email = user.Email,
            DisplayName = user.DisplayName,
            Status = user.Status,
            MfaEnabled = user.MfaEnabled,
            CreatedAt = user.created_at,
            ModifiedAt = user.modified_at,
            GroupId = user.UserGroupId
        };
    }
    public async Task<GeneralResponse> ChangePassword(int userId, ChangePasswordRequest request, CancellationToken ct = default)
    {
        var user = await _context.users
            .FirstOrDefaultAsync(u => u.UserId == userId, ct)
            ?? throw new KeyNotFoundException("User not found.");

        var result = _hasher.VerifyHashedPassword(user, user.Password ?? string.Empty, request.CurrentPassword);
        if (result == PasswordVerificationResult.Failed)
            throw new AppException("Current password is incorrect.");

        if (request.NewPassword != request.ConfirmNewPassword)
            throw new AppException("New password and confirmation do not match.");

        if (!PasswordPolicy.IsValid(request.NewPassword))
            throw new AppException("New password does not meet policy requirements.");

        user.Password = _hasher.HashPassword(user, request.NewPassword);

        await _context.SaveChangesAsync(ct);

        // End every other session; this one gets a new token so that the user stays signed in.
        await _tokens.RevokeAllRefreshTokensForUser(userId, ct);
        if (_http.HttpContext is { } http)
        {
            var ttl = TimeSpan.FromDays(_config.GetValue("Jwt:RefreshTokenDays", 30));
            var refreshToken = await _tokens.IssueRefreshTokenAsync(userId, ttl, ct);
            RefreshCookie.Set(http.Response, refreshToken, ttl,
                _config.GetValue<bool>("Cookie:CrossSite"),
                _config.GetValue<bool>("Cookie:IsHttps") || http.Request.IsHttps);
        }

        return new GeneralResponse("Password changed successfully.");
    }

    public async Task<MfaSetupResponse> SetupMfa(int userId, CancellationToken ct = default)
    {
        var user = await _context.users
            .FirstOrDefaultAsync(u => u.UserId == userId, ct)
            ?? throw new KeyNotFoundException("User not found.");
        if (string.IsNullOrWhiteSpace(user.MfaSecret))
        {
            user.MfaSecret = _mfa.GenerateSecret();
            await _context.SaveChangesAsync(ct);
        }

        var qrCodeUri = _mfa.GenerateQrCodeUri(user.MfaSecret, user.Email, "DokuFilesManager");

        return new MfaSetupResponse(user.MfaSecret, qrCodeUri);
    }
    public async Task<GeneralResponse> EnableMfa(int userId, string totpCode, CancellationToken ct = default)
    {
        var user = await _context.users
            .FirstOrDefaultAsync(u => u.UserId == userId, ct)
            ?? throw new KeyNotFoundException("User not found.");

        if (user.MfaEnabled)
            throw new AppException("Two-factor authentication is already enabled.");

        if (string.IsNullOrWhiteSpace(user.MfaSecret))
            throw new AppException("MFA setup has not been started. Please generate a QR code first.");

        var code = (totpCode ?? string.Empty).Trim().Replace(" ", "");

        if (!_mfa.VerifyCode(user.MfaSecret, code))
            throw new AppException("Invalid verification code. Please try again.");

        user.MfaEnabled = true;
        await _context.SaveChangesAsync(ct);

        _logger.LogInformation("User {UserId} enabled MFA", userId);

        return new GeneralResponse("Two-factor authentication has been enabled successfully.");
    }
    public async Task<GeneralResponse> DisableMfa(int userId, string password, CancellationToken ct = default)
    {
        var user = await _context.users
            .FirstOrDefaultAsync(u => u.UserId == userId, ct)
            ?? throw new KeyNotFoundException("User not found.");

        if (!user.MfaEnabled)
            throw new AppException("Two-factor authentication is not enabled.");

        var result = _hasher.VerifyHashedPassword(user, user.Password ?? string.Empty, password);

        if (result == PasswordVerificationResult.Failed)
            throw new AppException("Incorrect password.");

        user.MfaEnabled = false;
        user.MfaSecret = null;
        await _context.SaveChangesAsync(ct);

        _logger.LogInformation("User {UserId} disabled MFA", userId);

        return new GeneralResponse("Two-factor authentication has been disabled.");
    }
    public async Task<GeneralResponse> AdminDisableMfa(int userId, CancellationToken ct = default)
    {
        var user = await _context.users
            .FirstOrDefaultAsync(u => u.UserId == userId, ct)
            ?? throw new KeyNotFoundException($"User with ID {userId} not found.");

        if (!user.MfaEnabled)
            throw new AppException("Two-factor authentication is not enabled for this user.");

        await EnsureMayManage(user, null, ct);

        user.MfaEnabled = false;
        user.MfaSecret = null;
        await _context.SaveChangesAsync(ct);

        _logger.LogInformation("Admin force-disabled MFA for user {UserId}", userId);

        return new GeneralResponse("Two-factor authentication has been disabled for this user.");
    }

    //Private helpers
    private async Task<bool> SendActivationForUser(User user, string origin, CancellationToken ct)
    {
        var existingTokens = await _context.Set<VerificationToken>()
            .Where(vt => vt.UserId == user.UserId
                      && vt.Purpose == TokenPurpose.Activation
                      && !vt.Revoked)
            .ToListAsync(ct);

        foreach (var token in existingTokens)
            token.Revoked = true;

        var activationTokenPlain = TokenHelper.NewToken();
        var newVerificationToken = new VerificationToken
        {
            UserId = user.UserId,
            Purpose = TokenPurpose.Activation,
            TokenHash = TokenHelper.Sha256Hex(activationTokenPlain),
            ExpiresAt = DateTime.UtcNow.AddHours(24),
            Revoked = false
        };

        await _context.Set<VerificationToken>().AddAsync(newVerificationToken, ct);
        await _context.SaveChangesAsync(ct);

        try
        {
            await _emailService.SendActivationEmail(
                user.Email, user.DisplayName, activationTokenPlain, origin, ct);

            _logger.LogInformation("Activation email sent for user: {UserId}", user.UserId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send activation email for user: {UserId}", user.UserId);
            return false;
        }
    }
    private static ResendActivationResponse ToResendResponse(User user, bool sent) => new()
    {
        Email = user.Email,
        Message = sent
            ? "Activation email has been sent. Please check your inbox."
            : "The activation email could not be sent. Please try again later.",
        SentAt = DateTime.UtcNow
    };
    /// <summary>
    /// Invited and suspended users share the same status. Only an invited user has no password yet,
    /// and only they may get an activation link, or a suspended user could reactivate their own account.
    /// </summary>
    private static bool IsWaitingForActivation(User user)
        => user.Status == UserStatus.Suspended && string.IsNullOrEmpty(user.Password);
    private static void EnsureWaitingForActivation(User user)
    {
        if (!IsWaitingForActivation(user))
            throw new AppException("This account is not waiting for activation.");
    }
    /// <summary>Only administrators may change administrators or make someone one.</summary>
    private async Task EnsureMayManage(User target, int? newGroupId, CancellationToken ct)
    {
        if (target.UserGroupId != UserGroup.AdministratorsId && newGroupId != UserGroup.AdministratorsId)
            return;

        var claim = _http.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? _http.HttpContext?.User.FindFirst("sub")?.Value;

        var isAdmin = int.TryParse(claim, out var currentUserId) && await _context.users
            .AnyAsync(u => u.UserId == currentUserId && u.UserGroupId == UserGroup.AdministratorsId, ct);

        if (!isAdmin)
            throw new NotauthorizedException("Only an administrator can manage administrator accounts.");
    }
}
