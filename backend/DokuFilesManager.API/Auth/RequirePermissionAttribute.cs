using DokuFilesManager.Domain.Entities.Users;
using DokuFilesManager.Domain.Enums;
using Microsoft.AspNetCore.Authorization;

namespace DokuFilesManager.API.Auth;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true, Inherited = true)]
public sealed class RequirePermissionAttribute : AuthorizeAttribute
{
    public RequirePermissionAttribute(UserPermissionDefaultTask resource, PermissionAction action)
    {
        Policy = PermissionPolicyNames.Single(resource, action);
    }

    public RequirePermissionAttribute(string resource, PermissionAction action)
    {
        Policy = $"PERM:S:{resource}:{action}";
    }
}
