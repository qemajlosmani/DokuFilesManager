using DokuFilesManager.Application.Abstraction;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DokuFilesManager.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboard;

    public DashboardController(IDashboardService dashboard)
        => _dashboard = dashboard;

    [HttpGet]
    [Authorize(Policy = "dashboard.Read")]
    public async Task<IActionResult> Get(CancellationToken ct)
        => Ok(await _dashboard.GetDashboard(ct));
}