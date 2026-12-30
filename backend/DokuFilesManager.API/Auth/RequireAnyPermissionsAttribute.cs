using Microsoft.AspNetCore.Authorization;

namespace DokuFilesManager.API.Auth;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true, Inherited = true)]
public sealed class RequireAnyPermissionsAttribute : AuthorizeAttribute
{
    public RequireAnyPermissionsAttribute(params string[] policyNames)
    {
        if (policyNames is null || policyNames.Length == 0)
            throw new ArgumentException("At least one policy name is required.", nameof(policyNames));

        Policy = PermissionPolicyNames.Any(policyNames);
    }
}
