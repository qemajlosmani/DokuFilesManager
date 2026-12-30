using DokuFilesManager.Application.Abstraction;
using DokuFilesManager.Infrastructure.Persistence;
using DokuFilesManager.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace DokuFilesManager.Application.Auth;

public class JwtTokenService : ITokenService
{
    private readonly JwtOptions _opts;
    private readonly DataContext _db;

    public JwtTokenService(IOptions<JwtOptions> opts, DataContext db)
    {
        _opts = opts.Value;
        _db = db;
    }
    public (string AccessToken, DateTime ExpiresAtUtc) CreateAccessToken(int UserId, string email) => CreateAccessToken(UserId, email, extraClaims: null);
    public (string AccessToken, DateTime ExpiresAtUtc) CreateAccessToken(int UserId, string email, IReadOnlyDictionary<string, string>? extraClaims)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opts.SigningKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var now = DateTime.UtcNow;
        var expires = now.AddMinutes(_opts.AccessTokenMinutes);

        var claims = BuildClaims(UserId, email, extraClaims, now);

        var token = new JwtSecurityToken(
            issuer: _opts.Issuer,
            audience: _opts.Audience,
            claims: claims,
            notBefore: now,
            expires: expires,
            signingCredentials: creds);

        var jwt = new JwtSecurityTokenHandler().WriteToken(token);
        return (jwt, expires);
    }

    public (string AccessToken, DateTime ExpiresAtUtc) CreateAccessToken(int userId, string email, IReadOnlyDictionary<string, string>? extraClaims, TimeSpan customExpiry)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opts.SigningKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var now = DateTime.UtcNow;
        var expires = now.Add(customExpiry);
        var claims = BuildClaims(userId, email, extraClaims, now);

        var token = new JwtSecurityToken(
            issuer: _opts.Issuer,
            audience: _opts.Audience,
            claims: claims,
            notBefore: now,
            expires: expires,
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }

    public async Task<string> IssueRefreshTokenAsync(int UserId, TimeSpan ttl, CancellationToken ct = default)
    {
        var token = TokenHelper.NewToken();
        var hash = TokenHelper.Sha256Hex(token);

        await _db.refresh_tokens.AddAsync(new Domain.Entities.Users.RefreshToken
        {
            UserId = UserId,
            TokenHash = hash,
            ExpiresAt = DateTime.UtcNow.Add(ttl)
        }, ct);

        await _db.SaveChangesAsync(ct);
        return token;
    }
    public async Task<(string AccessToken, string RefreshToken, DateTime ExpiresAtUtc)>
    RefreshAsync(string refreshToken, IReadOnlyDictionary<string, string>? extraClaims = null, CancellationToken ct = default)
    {
        var hash = TokenHelper.Sha256Hex(refreshToken);
        var rt = await _db.refresh_tokens
            .Include(x => x.User)
            .FirstOrDefaultAsync(x => x.TokenHash == hash && !x.Revoked, ct);

        if (rt is null || rt.ExpiresAt < DateTime.UtcNow)
            throw new UnauthorizedAccessException("Invalid refresh token");

        // pass extraClaims so act_client is embedded again
        var (access, exp) = CreateAccessToken(rt.UserId, rt.User.Email, extraClaims);

        rt.Revoked = true;
        var newRt = await IssueRefreshTokenAsync(rt.UserId, TimeSpan.FromDays(_opts.RefreshTokenDays), ct);
        await _db.SaveChangesAsync(ct);

        return (access, newRt, exp);
    }
    private static IEnumerable<Claim> BuildClaims(int userId, string email, IReadOnlyDictionary<string, string>? extraClaims, DateTime nowUtc)
    {
        // Standard identity claims
        yield return new Claim(JwtRegisteredClaimNames.Sub, userId.ToString());
        yield return new Claim(JwtRegisteredClaimNames.Email, email);
        yield return new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString());
        yield return new Claim(JwtRegisteredClaimNames.Iat,
            new DateTimeOffset(nowUtc).ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64);

        if (extraClaims is not null)
            foreach (var kv in extraClaims)
                yield return new Claim(kv.Key, kv.Value);
    }
    public async Task RevokeRefreshToken(string refreshToken, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            return;

        var normalized = NormalizeRefreshToken(refreshToken);
        var hash = TokenHelper.Sha256Hex(normalized);

        var found = await _db.refresh_tokens
            .Where(t => t.TokenHash == hash && !t.Revoked)
            .ToListAsync(ct);

        if (found.Count == 0) return;

        foreach (var t in found)
        {
            t.Revoked = true;
        }

        await _db.SaveChangesAsync(ct);
    }
    public async Task RevokeAllRefreshTokensForUser(int userId, CancellationToken ct = default)
    {
        var tokens = await _db.refresh_tokens
            .Where(t => t.UserId == userId && !t.Revoked && t.ExpiresAt > DateTime.UtcNow)
            .ToListAsync(ct);

        if (tokens.Count == 0) return;

        foreach (var t in tokens)
        {
            t.Revoked = true;
        }

        await _db.SaveChangesAsync(ct);
    }
    private static string NormalizeRefreshToken(string token)
    {
        var s = (token ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(s)) return s;

        try
        {
            if (s.Contains('%')) s = Uri.UnescapeDataString(s);
        }
        catch { }
        return s;
    }

}