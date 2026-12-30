using Microsoft.AspNetCore.Http;

namespace DokuFilesManager.Contracts.File;


public class UploadFileFormRequest
{
    public IFormFile File { get; set; } = default!;
    public int CategoryId { get; set; }
    public string? Description { get; set; }
    public List<string> Tags { get; set; } = new();
    public bool FromScanner { get; set; } = false;
}