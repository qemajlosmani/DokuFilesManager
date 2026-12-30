using DokuFilesManager.Domain.Entities.Users;
using DokuFilesManager.Domain.Enums;
using Microsoft.AspNetCore.Authorization;

namespace DokuFilesManager.Application.Auth;

public enum PermissionMatchMode { Single, Any }
public sealed record PermissionAtom(UserPermissionDefaultTask Resource, PermissionAction Action);
public sealed record PermissionRequirement(string ResourceCode, PermissionAction Action) : IAuthorizationRequirement;