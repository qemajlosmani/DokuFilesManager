using DokuFilesManager.Application.Abstraction;
using DokuFilesManager.Contracts.Common;
using DokuFilesManager.Contracts.Permissions;
using DokuFilesManager.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DokuFilesManager.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class PermissionsController : ControllerBase
{

    private readonly IPermissionsService _permissionsService;
    public PermissionsController(IPermissionsService permissionsService)
    {
        _permissionsService = permissionsService;
    }

    [HttpGet("get-groups")]
    [Authorize(Policy = "permissions.groups.Read")]
    public async Task<ActionResult<CursorPagedResult<PermissionGroupResponse>>> GetGroups(
    [FromQuery] string? cursor = null,
    [FromQuery] int pageSize = 50,
    [FromQuery] CursorDirection direction = CursorDirection.Next,
    CancellationToken ct = default)
    {
        var result = await _permissionsService.GetGroups(pageSize, cursor, direction, ct);
        return Ok(result);
    }


    [HttpGet("get-group")]
    [Authorize(Policy = "permissions.groups.Read")]
    public async Task<PermissionGroupResponse> GetGroupById(int groupId, CancellationToken ct)
    {
        var result = await _permissionsService.GetGroupById(groupId, ct);
        return result;
    }


    [HttpPost("create-group")]
    [Authorize(Policy = "permissions.groups.Create")]
    public async Task<GeneralResponse> CreateGroup(CreateGroupRequest request, CancellationToken ct = default)
    {
        var result = await _permissionsService.CreateGroup(request, ct);
        return result;
    }

    [HttpPut("update-group")]
    [Authorize(Policy = "permissions.groups.Update")]
    public async Task<GeneralResponse> UpdateGroup(int groupId, UpdateGroupRequest request, CancellationToken ct)
    {
        var result = await _permissionsService.UpdateGroup(groupId, request, ct);
        return result;
    }

    [HttpDelete("delete-group/{groupId:int}")]
    [Authorize(Policy = "permissions.groups.Delete")]
    public async Task<GeneralResponse> DeleteGroup(int groupId, CancellationToken ct)
    {
        return await _permissionsService.DeleteGroup(groupId, ct);
    }

    [HttpGet("get-category-permissions/{groupId}")]
    [Authorize(Policy = "permissions.assignments.Read")]
    public async Task<IActionResult> GetCategoryPermissions(int groupId, CancellationToken ct)
    {
        var result = await _permissionsService.GetCategoryPermissions(groupId, ct);
        return Ok(result);
    }

    [HttpPut("set-category-permissions/{groupId}")]
    [Authorize(Policy = "permissions.assignments.Update")]
    public async Task<IActionResult> SetCategoryPermissions(
        int groupId,
        [FromBody] SetCategoryPermissionsRequest request,
        CancellationToken ct)
    {
        var result = await _permissionsService.SetCategoryPermissions(groupId, request, ct);
        return Ok(result);
    }


    [HttpGet("get-group-permissions/{groupId:int}")]
    [Authorize(Policy = "permissions.assignments.Read")]
    public async Task<GroupPermissionsResponse> GetGroupPermissions(int groupId, CancellationToken ct = default)
    {
        var result = await _permissionsService.GetGroupPermissions(groupId, ct);
        return result;
    }


    [HttpPut("set-group-permissions/{groupId:int}")]
    [Authorize(Policy = "permissions.assignments.Update")]
    public async Task<GeneralResponse> SetGroupPermissions(int groupId, [FromBody] SetPermissionsRequest request, CancellationToken ct)
    {
        var result = await _permissionsService.SetGroupPermissions(groupId, request, ct);
        return result;
    }


    [HttpGet("get-my-permissions")]
    [Authorize]
    public async Task<ActionResult<MyEffectivePermissionsResponse>> GetMine(CancellationToken ct)
    {
        var resp = await _permissionsService.GetMyEffectivePermissions(ct);
        return Ok(resp);
    }


}