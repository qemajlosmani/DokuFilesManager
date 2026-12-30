using DokuFilesManager.Scanner.Models;
using DokuFilesManager.Scanner.Services;
using Microsoft.AspNetCore.Mvc;

namespace DokuFilesManager.Scanner.Controllers;

[Route("api/[controller]")]
[ApiController]
public class ScannerController : ControllerBase
{
    private readonly IWiaScannerService _scanner;
    private readonly IConfiguration _config;
    private readonly ILogger<ScannerController> _logger;

    public ScannerController(IWiaScannerService scanner, IConfiguration config, ILogger<ScannerController> logger)
    {
        _scanner = scanner;
        _config = config;
        _logger = logger;
    }

    [HttpGet("status")]
    public IActionResult GetStatus()
    {
        return Ok(new
        {
            Running = true,
            Version = "1.1.0",
            MachineName = Environment.MachineName,
            Timestamp = DateTime.UtcNow
        });
    }

    [HttpGet("devices")]
    public async Task<ActionResult<List<ScannerDevice>>> GetDevices()
    {
        try
        {
            var devices = await _scanner.GetAvailableScannersAsync();
            return Ok(devices);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to list scanner devices.");
            return StatusCode(500, new { Message = "Failed to retrieve scanner devices.", Detail = ex.Message });
        }
    }

    [HttpPost("scan")]
    public async Task<ActionResult<ScanResult>> Scan([FromBody] ScanRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.BearerToken))
            return BadRequest(new { Message = "BearerToken is required to authenticate the upload." });

        var mainApiBaseUrl = _config["MainApi:BaseUrl"];
        if (string.IsNullOrWhiteSpace(mainApiBaseUrl))
            return StatusCode(500, new { Message = "MainApi:BaseUrl is not configured in appsettings.json." });

        var result = await _scanner.ScanAndUploadAsync(request, mainApiBaseUrl, ct);

        return result.Success ? Ok(result) : StatusCode(500, result);
    }

    [HttpPost("scan-only")]
    public async Task<ActionResult<ScanOnlyResult>> ScanOnly(ScanOnlyRequest request, CancellationToken ct)
    {
        var result = await _scanner.ScanToTempAsync(request, ct);
        return Ok(result);
    }

    [HttpPost("confirm")]
    public async Task<ActionResult<ScanResult>> Confirm([FromBody] ConfirmScanRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.TempFileId))
            return BadRequest(new { Message = "TempFileId is required." });

        if (string.IsNullOrWhiteSpace(request.BearerToken))
            return BadRequest(new { Message = "BearerToken is required to authenticate the upload." });

        var result = await _scanner.UploadTempFileAsync(request, ct);
        return result.Success ? Ok(result) : StatusCode(500, result);
    }

    public class ConfirmScanRequest
    {
        public string TempFileId { get; set; } = string.Empty;
        public string OutputFormat { get; set; } = "PDF";
        public string BearerToken { get; set; } = string.Empty;
        public int? CategoryId { get; set; }
        public string? FileName { get; set; }
    }
}
