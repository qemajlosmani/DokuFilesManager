using DokuFilesManager.Domain.Entities.Users;
using DokuFilesManager.Domain.Enums;
using Microsoft.AspNetCore.Authorization;

namespace DokuFilesManager.API.Auth;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
public sealed class AuthorizePermissionAttribute : AuthorizeAttribute
{
    public AuthorizePermissionAttribute(UserPermissionDefaultTask resource, PermissionAction action)
    {
        Policy = $"perm:{resource}.{action}";
    }
    public AuthorizePermissionAttribute(params string[] anyOfPermissionNames)
    {
        if (anyOfPermissionNames is null || anyOfPermissionNames.Length == 0)
            throw new ArgumentException("Provide at least one permission name.", nameof(anyOfPermissionNames));

        Policy = $"perm:any({string.Join('|', anyOfPermissionNames)})";
    }
}