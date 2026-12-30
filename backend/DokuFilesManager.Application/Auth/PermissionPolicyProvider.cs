using DokuFilesManager.Domain.Enums;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace DokuFilesManager.Application.Auth;

public sealed class PermissionPolicyProvider : IAuthorizationPolicyProvider
{
    private readonly DefaultAuthorizationPolicyProvider _fallback;

    public PermissionPolicyProvider(IOptions<AuthorizationOptions> options)
        => _fallback = new DefaultAuthorizationPolicyProvider(options);

    public Task<AuthorizationPolicy> GetDefaultPolicyAsync()
        => _fallback.GetDefaultPolicyAsync();

    public Task<AuthorizationPolicy?> GetFallbackPolicyAsync()
        => _fallback.GetFallbackPolicyAsync();

    public Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (TryParsePolicy(policyName, out var resourceCode, out var action))
        {
            var policy = new AuthorizationPolicyBuilder(JwtBearerDefaults.AuthenticationScheme)
                .RequireAuthenticatedUser()
                .AddRequirements(new PermissionRequirement(resourceCode, action))
                .Build();

            return Task.FromResult<AuthorizationPolicy?>(policy);
        }

        return _fallback.GetPolicyAsync(policyName);
    }

    private static bool TryParsePolicy(
        string policyName,
        out string resourceCode,
        out PermissionAction action)
    {
        resourceCode = string.Empty;
        action = default;

        if (string.IsNullOrWhiteSpace(policyName))
            return false;

        if (policyName.StartsWith("PERM:S:", StringComparison.OrdinalIgnoreCase))
        {
            var parts = policyName.Split(':');
            if (parts.Length == 4 && Enum.TryParse(parts[3], ignoreCase: true, out PermissionAction parsedAction))
            {
                resourceCode = parts[2].Trim().ToLowerInvariant();
                action = parsedAction;
                return true;
            }
            return false;
        }

        var lastDot = policyName.LastIndexOf('.');
        if (lastDot <= 0 || lastDot == policyName.Length - 1)
            return false;

        var resource = policyName[..lastDot].Trim();
        var actionPart = policyName[(lastDot + 1)..].Trim();

        if (!Enum.TryParse(actionPart, ignoreCase: true, out PermissionAction dotAction))
            return false;

        resourceCode = resource;
        action = dotAction;
        return true;
    }
}
