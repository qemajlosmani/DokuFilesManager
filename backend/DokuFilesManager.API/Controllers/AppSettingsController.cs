using DokuFilesManager.Application.Abstraction;
using DokuFilesManager.Contracts.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DokuFilesManager.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class AppSettingsController : ControllerBase
{
    private readonly IAppSettingsService _settings;

    public AppSettingsController(IAppSettingsService settings)
    {
        _settings = settings;
    }
    [HttpGet("public")]
    [AllowAnonymous]
    public async Task<IActionResult> GetPublic(CancellationToken ct)
    {
        var result = await _settings.GetPublic(ct);
        return Ok(result);
    }

    [HttpGet]
    [Authorize(Policy = "settings.Read")]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var result = await _settings.GetAllSettings(ct);
        return Ok(result);
    }

    [HttpPatch("{key}")]
    [Authorize(Policy = "settings.Update")]
    public async Task<IActionResult> Update(string key, [FromBody] UpdateAppSettingRequest request, CancellationToken ct)
    {
        request.Key = key;
        await _settings.UpdateSettings(key, request, ct);
        return Ok(new { message = $"Setting '{key}' updated successfully." });
    }

    [HttpPut("bulk")]
    [Authorize(Policy = "settings.Update")]
    public async Task<IActionResult> BulkUpdate([FromBody] List<UpdateAppSettingRequest> requests, CancellationToken ct)
    {
        await _settings.BulkUpdate(requests, ct);
        return Ok(new { message = "Settings updated successfully." });
    }
}