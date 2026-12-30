namespace DokuFilesManager.Application.Abstraction;

public interface ITextExtractionService
{
    Task<ExtractionResult> ExtractAsync(string absolutePath, string mimeType, CancellationToken ct = default);
}

public record ExtractionResult(bool Success, string? Text, string? ErrorMessage);