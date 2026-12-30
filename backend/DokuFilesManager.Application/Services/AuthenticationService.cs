using DokuFilesManager.Application.Abstraction;
using DokuFilesManager.Application.Auth;
using DokuFilesManager.Application.Email;
using DokuFilesManager.Application.Extensions;
using DokuFilesManager.Application.Mfa;
using DokuFilesManager.Contracts.Authentication;
using DokuFilesManager.Contracts.Common;
using DokuFilesManager.Contracts.Exceptions;
using DokuFilesManager.Domain.Entities.Users;
using DokuFilesManager.Domain.Enums;
using DokuFilesManager.Infrastructure.Persistence;
using DokuFilesManager.Infrastructure.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Security.Authentication;
using System.Security.Cryptography;

namespace DokuFilesManager.Application.Services;

public class AuthenticationService : IAuthenticationService
{
    private readonly DataContext _context;
    private const string LoginFailed =
        "The email or password is not correct, or the account is locked. After 10 wrong attempts an account is locked for 15 minutes.";
    private const string InvalidResetLink = "The link is not valid or has expired. Please request a new one.";
    private static readonly string UnknownUserHash = new PasswordHasher<User>().HashPassword(new User(), TokenHelper.NewToken());

    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<AuthenticationService> _logger;
    private readonly ITokenService _tokens;
    private readonly PasswordHasher<User> _hasher = new();
    private readonly JwtOptions _jwt;
    private readonly IMfaService _mfa;
    private readonly IHttpContextAccessor _http;
    private readonly IConfiguration _config;

    public AuthenticationService(
        DataContext context,
        IServiceScopeFactory scopes,
        ILogger<AuthenticationService> logger,
        ITokenService tokens,
        PasswordHasher<User> hasher,
        IOptions<JwtOptions> jwtOptions,
        IMfaService mfa,
        IHttpContextAccessor http,
        IConfiguration config)
    {
        _context = context;
        _scopes = scopes;
        _logger = logger;
        _tokens = tokens;
        _hasher = hasher;
        _jwt = jwtOptions.Value;
        _mfa = mfa;
        _http = http;
        _config = config;
    }

    public async Task<LoginResponse> Login(LoginRequest request, CancellationToken ct = default)
    {
        static Task Delay() => Task.Delay(RandomNumberGenerator.GetInt32(25, 75));

        var email = (request.Email ?? string.Empty).Trim().ToLowerInvariant();

        var user = await _context.users
            .FirstOrDefaultAsync(x => x.Email == email, ct);

        // Unknown email, wrong password and locked account get the same answer after the same
        // work, so that nobody can find out which accounts exist or guess on during a lock.
        if (user is null || user.LockedUntil > DateTimeOffset.UtcNow)
        {
            _hasher.VerifyHashedPassword(new User(), UnknownUserHash, request.Password ?? string.Empty);
            await Delay();
            throw new AppException(LoginFailed);
        }

        // An invited user has no password yet; the dummy hash keeps the time the same.
        var hasPassword = !string.IsNullOrEmpty(user.Password);
        var result = _hasher.VerifyHashedPassword(user, hasPassword ? user.Password! : UnknownUserHash, request.Password ?? string.Empty);
        if (!hasPassword || result == PasswordVerificationResult.Failed)
        {
            await RegisterFailedLogin(user, ct);
            await Delay();
            throw new AppException(LoginFailed);
        }

        if (user.Status != UserStatus.Active)
        {
            await Delay();
            throw new AppException("Username is suspended. Please contact Administrator!");
        }

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
            user.Password = _hasher.HashPassword(user, request.Password!);

        if (user.MfaEnabled)
        {
            if (string.IsNullOrWhiteSpace(request.mfaCode))
            {
                return new LoginResponse(
                    userId: user.UserId,
                    RequiresMfa: true,
                    MfaTicket: null,
                    MfaExpiresAt: null,
                    AccessToken: null,
                    ExpiresAt: null,
                    DisplayName: null,
                    Email: null
                );
            }

            if (string.IsNullOrWhiteSpace(user.MfaSecret))
            {
                await Delay();
                throw new AppException("MFA is not fully configured for this account.");
            }

            var code = request.mfaCode.Trim().Replace(" ", "");
            var isValidTotp = _mfa.VerifyCode(user.MfaSecret!, code);

            if (!isValidTotp)
            {
                await RegisterFailedLogin(user, ct);
                await Delay();
                throw new AppException("Invalid MFA code.");
            }

        }

        user.FailedLoginCount = 0;
        user.LockedUntil = null;
        await _context.SaveChangesAsync(ct);

        var (access, exp) = _tokens.CreateAccessToken(user.UserId, user.Email, extraClaims: BuildLoginClaims(user));
        var refreshTtl = TimeSpan.FromDays(_jwt.RefreshTokenDays);
        var refresh = await _tokens.IssueRefreshTokenAsync(user.UserId, refreshTtl, ct);

        var http = _http.HttpContext!;
        var crossSite = GetCookieSettings(out var isHttps);
        RefreshCookie.Set(http.Response, refresh, refreshTtl, crossSite, isHttps);

        return new LoginResponse(
            userId: user.UserId,
            RequiresMfa: false,
            MfaTicket: null,
            MfaExpiresAt: null,
            AccessToken: access,
            ExpiresAt: exp,
            DisplayName: user.DisplayName,
            Email: user.Email
        );
    }
    public async Task Logout(CancellationToken ct = default)
    {
        var http = _http.HttpContext ?? throw new AppException("No HttpContext");

        var incoming = RefreshCookie.Get(http.Request);
        if (!string.IsNullOrWhiteSpace(incoming))
            await _tokens.RevokeRefreshToken(incoming, ct);

        var crossSite = GetCookieSettings(out var isHttps);
        RefreshCookie.Clear(http.Response, crossSite, isHttps);
    }
    public async Task<RefreshTokenResponse> RefreshToken(CancellationToken ct = default)
    {
        var http = _http.HttpContext ?? throw new AppException("No HttpContext");

        var crossSite = GetCookieSettings(out var isHttps);
        var cookieToken = RefreshCookie.Get(http.Request);


        if (string.IsNullOrWhiteSpace(cookieToken))
            throw new AuthenticationException("Missing refresh token");

        var refreshTokenEntity = await _context.refresh_tokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.TokenHash == TokenHelper.Sha256Hex(cookieToken)
                                    && !rt.Revoked
                                    && rt.ExpiresAt > DateTime.UtcNow, ct);

        if (refreshTokenEntity == null)
            throw new AuthenticationException("Invalid refresh token");

        var user = refreshTokenEntity.User;

        if (user.LockedUntil is not null && user.LockedUntil > DateTime.UtcNow)
        {
            var until = user.LockedUntil.Value.UtcDateTime.ToString("dd.MM.yyyy HH:mm");
            throw new AuthenticationException($"Account is locked until {until} UTC");
        }

        if (user.Status != UserStatus.Active)
            throw new AuthenticationException("Account is suspended");

        var (access, newRefresh, exp) = await _tokens.RefreshAsync(cookieToken, BuildLoginClaims(user), ct);

        RefreshCookie.Set(http.Response, newRefresh, TimeSpan.FromDays(_jwt.RefreshTokenDays), crossSite, isHttps);
        http.Response.Headers.CacheControl = "no-store";
        http.Response.Headers.Pragma = "no-cache";

        return new RefreshTokenResponse(access, exp);
    }
    public async Task<GeneralResponse> RequestPasswordReset(RequestPasswordResetRequest request, CancellationToken ct = default)
    {
        static Task Delay() => Task.Delay(RandomNumberGenerator.GetInt32(25, 75));

        var email = (request.Email ?? string.Empty).Trim().ToLowerInvariant();

        // The same answer in every case, so that nobody can find out which accounts exist.
        var answer = new GeneralResponse("If there is an account with this email, you will get a link to reset the password.");

        var origin = WebOrigin.Configured(_config);
        if (origin is null)
        {
            _logger.LogWarning("Password reset email not sent: App__PublicBaseUrl is not set. Set it to the address of the web app, for example https://doku.example.com.");
            await Delay();
            return answer;
        }

        var user = await _context.users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == email, ct);

        if (user is null || user.Status != UserStatus.Active)
        {
            await Delay();
            return answer;
        }

        var bytes = RandomNumberGenerator.GetBytes(32);
        var plain = WebEncoders.Base64UrlEncode(bytes);
        var hash = TokenHelper.Sha256Hex(plain);
        var expires = DateTime.UtcNow.AddMinutes(15);

        // Invalidate all previous active reset tokens for this user
        var activeTokens = await _context.verification_tokens
            .Where(t => t.UserId == user.UserId
                     && t.Purpose == TokenPurpose.PasswordReset
                     && t.ConsumedAt == null
                     && t.ExpiresAt > DateTime.UtcNow)
            .ToListAsync(ct);

        foreach (var t in activeTokens)
            t.ExpiresAt = DateTime.UtcNow;

        await _context.verification_tokens.AddAsync(new VerificationToken
        {
            UserId = user.UserId,
            Purpose = TokenPurpose.PasswordReset,
            TokenHash = hash,
            ExpiresAt = expires
        }, ct);

        await _context.SaveChangesAsync(ct);

        SendResetEmailInBackground(user.Email, user.DisplayName, plain, origin);

        return answer;
    }
    public async Task<ResetPasswordResponse> ResetPassword(ResetPasswordRequest request, CancellationToken ct = default)
    {
        static Task Delay() => Task.Delay(RandomNumberGenerator.GetInt32(25, 75));

        static string NormalizeToken(string raw)
        {
            var token = (raw ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(token)) return token;

            try { if (token.Contains('%')) token = Uri.UnescapeDataString(token); }
            catch { }

            if (token.Contains(' ')) token = token.Replace(' ', '+');

            token = token.Replace('+', '-').Replace('/', '_').TrimEnd('=');
            return token;
        }

        var email = (request.Email ?? string.Empty).Trim().ToLowerInvariant();
        var tokenRaw = request.Token ?? string.Empty;
        var newPassword = request.NewPassword ?? string.Empty;

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(tokenRaw))
        {
            await Delay();
            throw new AppException(InvalidResetLink);
        }

        var user = await _context.users
            .FirstOrDefaultAsync(u => u.Email == email, ct);

        if (user is null || user.Status != UserStatus.Active)
        {
            await Delay();
            throw new AppException(InvalidResetLink);
        }

        var token = NormalizeToken(tokenRaw);
        var hash = TokenHelper.Sha256Hex(token);

        var vt = await _context.verification_tokens
            .Where(t => t.UserId == user.UserId
                     && t.Purpose == TokenPurpose.PasswordReset
                     && t.TokenHash == hash)
            .FirstOrDefaultAsync(ct);

        if (vt is null || vt.ExpiresAt <= DateTime.UtcNow || vt.ConsumedAt is not null)
        {
            await Delay();
            throw new AppException(InvalidResetLink);
        }

        if (!PasswordPolicy.IsValid(newPassword))
        {
            await Delay();
            throw new AppException("Password does not meet policy requirements");
        }

        user.Password = _hasher.HashPassword(user, newPassword);
        user.FailedLoginCount = 0;
        user.LockedUntil = null;
        vt.ConsumedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(ct);

        // Whoever was signed in with the old password has to sign in again.
        await _tokens.RevokeAllRefreshTokensForUser(user.UserId, ct);

        return new ResetPasswordResponse(true);
    }

    // Private helpers
    /// <summary>Waiting for the mail server, or its error, would show that the account exists.</summary>
    private void SendResetEmailInBackground(string email, string? displayName, string token, string origin)
    {
        // The request, its services and its HttpContext are gone before the email is sent
        using var _ = ExecutionContext.SuppressFlow();
        Task.Run(async () =>
        {
            try
            {
                await using var scope = _scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IEmailService>()
                    .SendPasswordResetEmail(email, displayName, token, origin);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "The password reset email could not be sent. Check the email settings.");
            }
        });
    }
    private async Task RegisterFailedLogin(User user, CancellationToken ct)
    {
        user.FailedLoginCount += 1;
        if (user.FailedLoginCount >= 10)
        {
            user.LockedUntil = DateTimeOffset.UtcNow.AddMinutes(15);
            user.FailedLoginCount = 0;
        }
        await _context.SaveChangesAsync(ct);
    }
    private bool GetCookieSettings(out bool isHttps)
    {
        // Follow the request: the same server may be used over HTTP in the LAN and over HTTPS from outside.
        isHttps = _config.GetValue<bool>("Cookie:IsHttps") || _http.HttpContext?.Request.IsHttps == true;
        return _config.GetValue<bool>("Cookie:CrossSite");
    }
    private static IReadOnlyDictionary<string, string>? BuildLoginClaims(User user)
    {
        if (user.UserGroupId == UserGroup.AdministratorsId)
            return new Dictionary<string, string> { ["isSuperAdmin"] = "true" };

        return null;
    }
}