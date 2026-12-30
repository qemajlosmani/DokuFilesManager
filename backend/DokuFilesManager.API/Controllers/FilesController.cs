using DokuFilesManager.Application.Abstraction;
using DokuFilesManager.Contracts.Email;
using DokuFilesManager.Contracts.File;
using DokuFilesManager.Contracts.Filters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DokuFilesManager.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class FilesController : ControllerBase
{
    private readonly IFilesService _files;

    public FilesController(IFilesService files)
    {
        _files = files;
    }


    [HttpPost]
    [Authorize(Policy = "files.Create")]
    [RequestSizeLimit(104_857_600)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Upload([FromForm] UploadFileFormRequest form, CancellationToken ct)
    {
        if (form.File is null)
            return BadRequest(new { message = "No file was provided." });

        var request = new UploadFileRequest
        {
            FileStream = form.File.OpenReadStream(),
            OriginalFileName = form.File.FileName,
            ContentType = form.File.ContentType,
            Length = form.File.Length,
            CategoryId = form.CategoryId,
            Description = form.Description,
            Tags = form.Tags,
            FromScanner = form.FromScanner
        };

        var result = await _files.Upload(request, ct);
        return CreatedAtAction(nameof(GetById), new { fileId = result.FileId }, result);
    }

    [HttpGet("category/{categoryId:int}")]
    [Authorize(Policy = "files.Read")]
    public async Task<IActionResult> GetByCategory(int categoryId, [FromQuery] FileFilterRequest filter, CancellationToken ct)
    {
        var result = await _files.GetByCategory(categoryId, filter, ct);
        return Ok(result);
    }


    [HttpGet("{fileId:int}")]
    [Authorize(Policy = "files.Read")]
    public async Task<IActionResult> GetById(int fileId, CancellationToken ct)
    {
        var result = await _files.GetById(fileId, ct);
        return Ok(result);
    }


    [HttpGet("{fileId:int}/download")]
    [Authorize(Policy = "files.Read")]
    public async Task<IActionResult> Download(int fileId, CancellationToken ct)
    {
        var result = await _files.Download(fileId, ct);

        // Stream the file — ASP.NET Core disposes the stream after the response
        return File(result.Stream, result.MimeType, result.FileName);
    }


    [HttpPost("{fileId:int}/send-email")]
    [Authorize(Policy = "files.email.Create")]
    public async Task<IActionResult> SendFileByEmail(int fileId, [FromBody] SendFileEmailRequest request, CancellationToken ct)
    {
        if (request.To == null || request.To.Count == 0)
            return BadRequest(new { message = "At least one recipient is required." });

        if (string.IsNullOrWhiteSpace(request.Subject))
            return BadRequest(new { message = "Subject is required." });

        await _files.SendFileEmail(
            fileId,
            request.To,
            request.Cc,
            request.Bcc,
            request.Subject,
            request.Message,
            ct);

        return Ok(new { message = "Email sent successfully." });
    }


    [HttpGet("{id:int}/preview")]
    [Authorize(Policy = "files.Read")]
    public async Task<IActionResult> Preview(int id, CancellationToken ct)
    {
        var result = await _files.GetFilePreview(id, ct);

        var encodedFileName = Uri.EscapeDataString(result.FileName);

        var asciiFileName = RemoveNonAscii(result.FileName);

        Response.Headers.Append(
            "Content-Disposition",
            $"inline; filename=\"{asciiFileName}\"; filename*=UTF-8''{encodedFileName}"
        );

        Response.Headers.Append("X-Content-Type-Options", "nosniff");

        return File(result.Stream, result.MimeType);
    }

    private static string RemoveNonAscii(string input)
    {
        var safe = new string(input.Where(c => c < 128 && c != '"' && c != '\\').ToArray());
        return string.IsNullOrWhiteSpace(safe) ? "file" : safe;
    }


    [HttpPatch("{fileId:int}/rename")]
    [Authorize(Policy = "files.Update")]
    public async Task<IActionResult> Rename(int fileId, [FromBody] RenameFileRequest request, CancellationToken ct)
    {
        var result = await _files.Rename(fileId, request, ct);
        return Ok(result);
    }

    [HttpPatch("{fileId:int}/move")]
    [Authorize(Policy = "files.Update")]
    public async Task<IActionResult> Move(int fileId, [FromBody] MoveFileRequest request, CancellationToken ct)
    {
        var result = await _files.Move(fileId, request, ct);
        return Ok(result);
    }

    [HttpPatch("{fileId:int}/metadata")]
    [Authorize(Policy = "files.Update")]
    public async Task<IActionResult> UpdateMetadata(int fileId, [FromBody] UpdateFileMetadataRequest request, CancellationToken ct)
    {
        var result = await _files.UpdateMetadata(fileId, request, ct);
        return Ok(result);
    }


    [HttpDelete("{fileId:int}")]
    [Authorize(Policy = "files.Delete")]
    public async Task<IActionResult> Delete(int fileId, CancellationToken ct)
    {
        await _files.Delete(fileId, ct);
        return NoContent();
    }


    [HttpPatch("{id:int}/star")]
    [Authorize(Policy = "files.Update")]

    public async Task<IActionResult> SetStarred(int id, [FromBody] SetStarredRequest request, CancellationToken ct)
    {
        var result = await _files.SetStarred(id, request.Starred, ct);
        return Ok(result);
    }


    [HttpPost("zip")]
    [Authorize(Policy = "files.Read")]
    public async Task<IActionResult> DownloadZip([FromBody] DownloadZipRequest request, CancellationToken ct)
    {
        var result = await _files.DownloadZip(request.FileIds, ct);

        return File(
            result.Stream,
            "application/zip",
            result.FileName);
    }


    [HttpGet("search")]
    [Authorize(Policy = "files.Read")]
    public async Task<IActionResult> Search([FromQuery] FileSearchRequest request, CancellationToken ct)
    {
        var result = await _files.Search(request, ct);
        return Ok(result);
    }


    [HttpPost("{fileId:int}/retry-extraction")]
    [Authorize(Policy = "files.extraction.Update")]
    public async Task<IActionResult> RetryExtraction(int fileId, CancellationToken ct)
    {
        var result = await _files.RetryExtraction(fileId, ct);
        return Ok(result);
    }


}

public sealed record SetStarredRequest(bool Starred);
public sealed record DownloadZipRequest(IReadOnlyList<int> FileIds);
