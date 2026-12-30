using DokuFilesManager.Application.Abstraction;
using DokuFilesManager.Contracts.Storage;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text;
using Tesseract;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace DokuFilesManager.Application.Services;

public sealed class TextExtractionService : ITextExtractionService
{
    // Below this a PDF page counts as a scan, and its images are read with OCR.
    private const int MinTextLengthPerPage = 20;
    private const int MinImageSidePixels = 200;

    private readonly ILogger<TextExtractionService> _logger;
    private readonly IAppSettingsService _settings;
    private readonly StorageOptions _options;

    public TextExtractionService(ILogger<TextExtractionService> logger, IAppSettingsService settings, IOptions<StorageOptions> options)
    {
        _logger = logger;
        _settings = settings;
        _options = options.Value;
    }

    public async Task<ExtractionResult> ExtractAsync(string absolutePath, string mimeType, CancellationToken ct = default)
    {
        try
        {
            var ocrEnabled = await _settings.GetBool("ocr.enabled", true, ct);

            var text = mimeType.ToLowerInvariant() switch
            {
                "application/pdf" => await Task.Run(() => ExtractPdf(absolutePath, ocrEnabled, ct), ct),
                "image/jpeg" or "image/png" or "image/tiff" or "image/gif" when ocrEnabled
                    => await Task.Run(() => ExtractImage(absolutePath), ct),
                _ => null
            };

            return new ExtractionResult(true, string.IsNullOrWhiteSpace(text) ? null : text.Trim(), null);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Extraction failed for {Path}", absolutePath);
            return new ExtractionResult(false, null, ex.Message);
        }
    }

    private string ExtractPdf(string path, bool ocrEnabled, CancellationToken ct)
    {
        using var doc = PdfDocument.Open(path);
        var result = new StringBuilder();
        TesseractEngine? engine = null;

        try
        {
            foreach (var page in doc.GetPages())
            {
                ct.ThrowIfCancellationRequested();

                var text = string.Join(" ", page.GetWords().Select(w => w.Text));

                if (ocrEnabled && text.Length < MinTextLengthPerPage)
                {
                    foreach (var image in page.GetImages())
                    {
                        if (GetImageBytes(image) is not { } bytes) continue;

                        engine ??= CreateEngine();
                        using var pix = Pix.LoadFromMemory(bytes);
                        text += "\n" + Read(engine, pix);
                    }
                }

                result.AppendLine(text.Trim());
            }
        }
        finally
        {
            engine?.Dispose();
        }

        return result.ToString();
    }

    private string? ExtractImage(string path)
    {
        using var engine = CreateEngine();
        using var pix = Pix.LoadFromFile(path);
        return Read(engine, pix);
    }

    private static byte[]? GetImageBytes(IPdfImage image)
    {
        if (image.WidthInSamples < MinImageSidePixels || image.HeightInSamples < MinImageSidePixels)
            return null; // logos and icons

        var raw = image.RawBytes.ToArray();
        var isJpeg = raw.Length > 2 && raw[0] == 0xFF && raw[1] == 0xD8;

        return isJpeg ? raw : image.TryGetPng(out var png) ? png : null;
    }

    private static string? Read(TesseractEngine engine, Pix image)
    {
        using var page = engine.Process(image);
        return page.GetText()?.Trim();
    }

    private TesseractEngine CreateEngine()
    {
        var dataPath = Path.IsPathRooted(_options.TessDataPath)
            ? _options.TessDataPath
            : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, _options.TessDataPath));

        // Use the configured languages that are really there, so one missing file does not stop all OCR.
        var languages = _options.TessLanguages
            .Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(l => new FileInfo(Path.Combine(dataPath, $"{l}.traineddata")) is { Exists: true, Length: > 0 })
            .ToList();

        if (languages.Count == 0)
            throw new FileNotFoundException($"No OCR language files ({_options.TessLanguages}) found in '{dataPath}'.");

        return new TesseractEngine(dataPath, string.Join('+', languages), EngineMode.LstmOnly);
    }
}
