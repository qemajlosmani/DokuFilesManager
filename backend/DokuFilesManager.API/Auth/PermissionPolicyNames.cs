using DokuFilesManager.Domain.Entities.Users;
using DokuFilesManager.Domain.Enums;

namespace DokuFilesManager.API.Auth;

public static class PermissionPolicyNames
{
    public static string Join(UserPermissionDefaultTask resource, PermissionAction action)
        => $"{resource}.{action}";

    public static string Join(string resource, string action)
        => $"{resource}.{action}";

    public static string Single(UserPermissionDefaultTask resource, PermissionAction action)
        => $"PERM:S:{resource}:{action}";

    public static string Any(params string[] permissionNames)
        => $"PERM:A:{string.Join('|', permissionNames)}";
}