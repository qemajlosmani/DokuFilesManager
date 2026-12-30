using DokuFilesManager.Scanner.Models;
using NAPS2.Images;
using NAPS2.Images.Gdi;
using NAPS2.Scan;
using System.Collections.Concurrent;
using System.Drawing;
using System.Drawing.Imaging;
using static DokuFilesManager.Scanner.Controllers.ScannerController;

namespace DokuFilesManager.Scanner.Services;

public interface IWiaScannerService
{
    Task<List<ScannerDevice>> GetAvailableScannersAsync();
    Task<ScanOnlyResult> ScanToTempAsync(ScanOnlyRequest request, CancellationToken ct = default);
    Task<ScanResult> UploadTempFileAsync(ConfirmScanRequest request, CancellationToken ct = default);
    Task<ScanResult> ScanAndUploadAsync(ScanRequest request, string mainApiBaseUrl, CancellationToken ct = default);
}

public class WiaScannerService : IWiaScannerService, IDisposable
{
    private readonly ILogger<WiaScannerService> _logger;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    // Requests run at the same time, so the list must be thread-safe
    private readonly ConcurrentDictionary<string, string> _tempFiles = new();
    private readonly ScanningContext _scanningContext;

    private string MainApiBaseUrl =>
        _configuration["MainApi:BaseUrl"]?.TrimEnd('/')
        ?? throw new InvalidOperationException("MainApi:BaseUrl is not configured in appsettings.json.");

    public WiaScannerService(ILogger<WiaScannerService> logger, IHttpClientFactory httpClientFactory, IConfiguration configuration)
    {
        _logger = logger;
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _scanningContext = new ScanningContext(new GdiImageContext());
    }

    public async Task<List<ScannerDevice>> GetAvailableScannersAsync()
    {
        try
        {
            var controller = new ScanController(_scanningContext);
            var options = new ScanOptions { Driver = Driver.Wia };
            var devices = await controller.GetDeviceList(options);

            var result = devices.Select(d => new ScannerDevice
            {
                DeviceId = d.ID,
                Name = d.Name,
                Description = d.Name
            }).ToList();

            _logger.LogInformation("Found {Count} scanner(s).", result.Count);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to enumerate scanners via NAPS2.");
            return new List<ScannerDevice>();
        }
    }
    public List<ScannerDevice> GetAvailableScanners() => GetAvailableScannersAsync().GetAwaiter().GetResult();
    public async Task<ScanOnlyResult> ScanToTempAsync(ScanOnlyRequest request, CancellationToken ct)
    {
        var bmpPaths = new List<string>();
        string? tempFile = null;

        try
        {
            var (scanOptions, error) = await BuildScanOptionsAsync(
                request.DeviceId, request.Dpi, request.ColorMode, request.ScanSource);

            if (scanOptions is null)
                return new ScanOnlyResult { Success = false, ErrorDetail = error };

            bmpPaths = await ScanToBmpsAsync(scanOptions, ct);

            if (bmpPaths.Count == 0)
                return new ScanOnlyResult { Success = false, ErrorDetail = "No pages were scanned." };

            if (request.OutputFormat == "PDF")
            {
                tempFile = bmpPaths.Count == 1
                    ? await ConvertBmpToPdfAsync(bmpPaths[0], ct)
                    : await ConvertMultiPageBmpsToPdfAsync(bmpPaths, ct);
            }
            else
            {
                tempFile = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + ".png");
                using var bmp = new Bitmap(bmpPaths[0]);
                bmp.Save(tempFile, ImageFormat.Png);
            }

            string? previewBase64 = null;
            try
            {
                using var bmpForPreview = new Bitmap(bmpPaths[0]);
                var scale = Math.Min(1.0, 800.0 / bmpForPreview.Width);
                var thumb = bmpForPreview.GetThumbnailImage(
                    (int)(bmpForPreview.Width * scale),
                    (int)(bmpForPreview.Height * scale),
                    null, IntPtr.Zero);
                using var ms = new MemoryStream();
                thumb.Save(ms, ImageFormat.Png);
                previewBase64 = Convert.ToBase64String(ms.ToArray());
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not generate preview thumbnail.");
            }

            DeleteOldTempFiles();
            var tempId = Guid.NewGuid().ToString();
            _tempFiles[tempId] = tempFile;

            var ext = request.OutputFormat == "PDF" ? "pdf" : "png";

            return new ScanOnlyResult
            {
                Success = true,
                TempFileId = tempId,
                FileName = $"scan_{DateTime.Now:yyyyMMdd_HHmmss}.{ext}",
                PreviewBase64 = previewBase64,
                PageCount = bmpPaths.Count
            };
        }
        catch (Exception ex)
        {
            return new ScanOnlyResult { Success = false, ErrorDetail = ex.Message };
        }
        finally
        {
            DeleteFiles(bmpPaths);
        }
    }
    public async Task<ScanResult> ScanAndUploadAsync(ScanRequest request, string mainApiBaseUrl, CancellationToken ct = default)
    {
        var bmpPaths = new List<string>();
        string? tempFile = null;

        try
        {
            var (scanOptions, error) = await BuildScanOptionsAsync(
                request.DeviceId, request.Dpi, request.ColorMode, request.ScanSource);

            if (scanOptions is null)
                return new ScanResult { Success = false, Message = "Scanner not found.", ErrorDetail = error };

            bmpPaths = await ScanToBmpsAsync(scanOptions, ct);

            if (bmpPaths.Count == 0)
                return new ScanResult { Success = false, Message = "No pages were scanned." };

            var fileName = BuildFileName(request);

            if (request.OutputFormat == "PDF")
            {
                tempFile = bmpPaths.Count == 1
                    ? await ConvertBmpToPdfAsync(bmpPaths[0], ct)
                    : await ConvertMultiPageBmpsToPdfAsync(bmpPaths, ct);
                fileName = Path.ChangeExtension(fileName, ".pdf");
            }
            else
            {
                tempFile = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + ".png");
                using var bmp = new Bitmap(bmpPaths[0]);
                bmp.Save(tempFile, ImageFormat.Png);
                fileName = Path.ChangeExtension(fileName, ".png");
            }

            return await UploadToApiAsync(tempFile, fileName, request.BearerToken, request.CategoryId, mainApiBaseUrl, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ScanAndUploadAsync failed.");
            return new ScanResult
            {
                Success = false,
                Message = "Scan failed due to an unexpected error.",
                ErrorDetail = ex.Message
            };
        }
        finally
        {
            DeleteFiles(bmpPaths);
            if (tempFile is not null && File.Exists(tempFile))
                try { File.Delete(tempFile); } catch {}
        }
    }
    public async Task<ScanResult> UploadTempFileAsync(ConfirmScanRequest request, CancellationToken ct)
    {
        if (!_tempFiles.TryGetValue(request.TempFileId, out var tempPath))
            return new ScanResult { Success = false, Message = "Temp file not found. Please rescan." };

        var ext = request.OutputFormat?.Equals("PNG", StringComparison.OrdinalIgnoreCase) == true ? ".png" : ".pdf";
        var rawName = request.FileName?.Trim();
        var fileName = string.IsNullOrEmpty(rawName)
            ? $"scan_{DateTime.Now:yyyyMMdd_HHmmss}{ext}"
            : Path.ChangeExtension(rawName, ext);

        var result = await UploadToApiAsync(
            tempPath,
            fileName,
            request.BearerToken,
            request.CategoryId,
            MainApiBaseUrl,
            ct);

        // Keep the scan when the upload failed, so the user can try again without rescanning
        if (!result.Success)
            return result;

        _tempFiles.TryRemove(request.TempFileId, out _);
        if (File.Exists(tempPath))
            try { File.Delete(tempPath); } catch { }

        return result;
    }

    /// <summary>Removes scans that were never saved, for example because the dialog was closed.</summary>
    private void DeleteOldTempFiles()
    {
        foreach (var (id, path) in _tempFiles)
        {
            if (File.Exists(path) && File.GetLastWriteTimeUtc(path) > DateTime.UtcNow.AddHours(-12))
                continue;

            _tempFiles.TryRemove(id, out _);
            try { File.Delete(path); } catch (IOException) { }
        }
    }

    private async Task<(ScanOptions? options, string error)> BuildScanOptionsAsync(string? deviceId, int dpi, string colorMode, string scanSource)
    {
        var controller = new ScanController(_scanningContext);
        var deviceList = await controller.GetDeviceList(new ScanOptions { Driver = Driver.Wia });

        ScanDevice? device = deviceId is not null
            ? deviceList.FirstOrDefault(d => d.ID == deviceId)
            : deviceList.FirstOrDefault();

        if (device is null)
        {
            var errorMsg = deviceId is null
                ? "No scanners are connected to this machine."
                : $"Scanner with ID '{deviceId}' not found.";
            return (null, errorMsg);
        }

        bool useFeeder = string.Equals(scanSource, "Feeder", StringComparison.OrdinalIgnoreCase);

        var options = new ScanOptions
        {
            Driver = Driver.Wia,
            Device = device,
            PageSize = PageSize.A4,
            Dpi = dpi,
            UseNativeUI = false,
            StretchToPageSize = true,
            PaperSource = useFeeder ? PaperSource.Feeder : PaperSource.Flatbed,
            BitDepth = colorMode switch
            {
                "Grayscale" => BitDepth.Grayscale,
                "BlackAndWhite" => BitDepth.BlackAndWhite,
                _ => BitDepth.Color
            }
        };

        _logger.LogInformation(
            "Scan options built — Device: {Name} | DPI: {Dpi} | Color: {Color} | Source: {Source}",
            device.Name, dpi, colorMode, scanSource);

        return (options, string.Empty);
    }
    private async Task<List<string>> ScanToBmpsAsync(ScanOptions scanOptions, CancellationToken ct)
    {
        var bmpPaths = new List<string>();
        var controller = new ScanController(_scanningContext);
        int page = 0;

        await foreach (var image in controller.Scan(scanOptions).WithCancellation(ct))
        {
            page++;
            _logger.LogInformation("Page {Page} received from scanner.", page);

            var bmpPath = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + ".bmp");
            image.Save(bmpPath);
            image.Dispose();
            bmpPaths.Add(bmpPath);
        }

        _logger.LogInformation("Scan complete. Total pages: {Count}", bmpPaths.Count);
        return bmpPaths;
    }
    private static Task<string> ConvertBmpToPdfAsync(string bmpPath, CancellationToken ct)
    {
        var pdfPath = Path.ChangeExtension(bmpPath, ".pdf");

        using var bmp = new Bitmap(bmpPath);

        using var jpegStream = new MemoryStream();
        bmp.Save(jpegStream, ImageFormat.Jpeg);
        var jpegBytes = jpegStream.ToArray();

        var widthPt = (int)(bmp.Width * 72.0 / bmp.HorizontalResolution);
        var heightPt = (int)(bmp.Height * 72.0 / bmp.VerticalResolution);

        var contentStream = $"q {widthPt} 0 0 {heightPt} 0 0 cm /Im1 Do Q";
        var contentBytes = System.Text.Encoding.Latin1.GetBytes(contentStream);

        using var fs = new FileStream(pdfPath, FileMode.Create, FileAccess.Write);
        using var w = new StreamWriter(fs, System.Text.Encoding.Latin1, leaveOpen: true);

        var offsets = new long[5];

        w.Write("%PDF-1.4\n"); w.Flush();

        offsets[0] = fs.Position;
        w.Write("1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n"); w.Flush();

        offsets[1] = fs.Position;
        w.Write("2 0 obj\n<< /Type /Pages /Kids [3 0 R] /Count 1 >>\nendobj\n"); w.Flush();

        offsets[2] = fs.Position;
        w.Write($"3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {widthPt} {heightPt}] " +
                $"/Resources << /XObject << /Im1 4 0 R >> >> /Contents 5 0 R >>\nendobj\n");
        w.Flush();

        offsets[3] = fs.Position;
        w.Write($"4 0 obj\n<< /Type /XObject /Subtype /Image /Width {bmp.Width} /Height {bmp.Height} " +
                $"/ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length {jpegBytes.Length} >>\nstream\n");
        w.Flush();
        fs.Write(jpegBytes, 0, jpegBytes.Length);
        fs.Write(System.Text.Encoding.Latin1.GetBytes("\nendstream\nendobj\n"));

        offsets[4] = fs.Position;
        w.Write($"5 0 obj\n<< /Length {contentBytes.Length} >>\nstream\n"); w.Flush();
        fs.Write(contentBytes);
        fs.Write(System.Text.Encoding.Latin1.GetBytes("\nendstream\nendobj\n"));

        var xrefPos = fs.Position;
        w.Write("xref\n0 6\n0000000000 65535 f \n");
        foreach (var off in offsets)
            w.Write($"{off:D10} 00000 n \n");

        w.Write($"trailer\n<< /Size 6 /Root 1 0 R >>\nstartxref\n{xrefPos}\n%%EOF\n");
        w.Flush();

        return Task.FromResult(pdfPath);
    }
    private static Task<string> ConvertMultiPageBmpsToPdfAsync(List<string> bmpPaths, CancellationToken ct)
    {
        var pdfPath = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + ".pdf");
        int pageCount = bmpPaths.Count;

        var pages = bmpPaths.Select(path =>
        {
            var bmp = new Bitmap(path);
            using var ms = new MemoryStream();
            bmp.Save(ms, ImageFormat.Jpeg);
            return (
                Bmp: bmp,
                Bytes: ms.ToArray(),
                WPt: (int)(bmp.Width * 72.0 / bmp.HorizontalResolution),
                HPt: (int)(bmp.Height * 72.0 / bmp.VerticalResolution)
            );
        }).ToList();

        int totalObjects = 2 + pageCount * 3;

        using var fs = new FileStream(pdfPath, FileMode.Create, FileAccess.Write);
        using var w = new StreamWriter(fs, System.Text.Encoding.Latin1, leaveOpen: true);

        var offsets = new List<long>();

        w.Write("%PDF-1.4\n"); w.Flush();

        offsets.Add(fs.Position);
        w.Write("1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n"); w.Flush();

        var kidRefs = string.Join(" ", Enumerable.Range(0, pageCount).Select(i => $"{3 + i * 3} 0 R"));
        offsets.Add(fs.Position);
        w.Write($"2 0 obj\n<< /Type /Pages /Kids [{kidRefs}] /Count {pageCount} >>\nendobj\n");
        w.Flush();

        for (int i = 0; i < pageCount; i++)
        {
            var (bmp, jpegBytes, wPt, hPt) = pages[i];
            int pageObj = 3 + i * 3;
            int imageObj = pageObj + 1;
            int contentObj = pageObj + 2;

            var contentStr = $"q {wPt} 0 0 {hPt} 0 0 cm /Im1 Do Q";
            var contentBytes = System.Text.Encoding.Latin1.GetBytes(contentStr);

            offsets.Add(fs.Position);
            w.Write($"{pageObj} 0 obj\n" +
                    $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {wPt} {hPt}] " +
                    $"/Resources << /XObject << /Im1 {imageObj} 0 R >> >> " +
                    $"/Contents {contentObj} 0 R >>\nendobj\n");
            w.Flush();

            offsets.Add(fs.Position);
            w.Write($"{imageObj} 0 obj\n" +
                    $"<< /Type /XObject /Subtype /Image " +
                    $"/Width {bmp.Width} /Height {bmp.Height} " +
                    $"/ColorSpace /DeviceRGB /BitsPerComponent 8 " +
                    $"/Filter /DCTDecode /Length {jpegBytes.Length} >>\nstream\n");
            w.Flush();
            fs.Write(jpegBytes);
            fs.Write(System.Text.Encoding.Latin1.GetBytes("\nendstream\nendobj\n"));

            offsets.Add(fs.Position);
            w.Write($"{contentObj} 0 obj\n<< /Length {contentBytes.Length} >>\nstream\n");
            w.Flush();
            fs.Write(contentBytes);
            fs.Write(System.Text.Encoding.Latin1.GetBytes("\nendstream\nendobj\n"));
        }

        var xrefPos = fs.Position;
        w.Write($"xref\n0 {totalObjects + 1}\n0000000000 65535 f \n");
        foreach (var off in offsets)
            w.Write($"{off:D10} 00000 n \n");

        w.Write($"trailer\n<< /Size {totalObjects + 1} /Root 1 0 R >>\nstartxref\n{xrefPos}\n%%EOF\n");
        w.Flush();

        foreach (var (bmp, _, _, _) in pages) bmp.Dispose();

        return Task.FromResult(pdfPath);
    }
    private async Task<ScanResult> UploadToApiAsync(string filePath, string fileName, string bearerToken, int? categoryId, string mainApiBaseUrl, CancellationToken ct)
    {
        try
        {
            var client = _httpClientFactory.CreateClient("MainApi");
            client.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", bearerToken);

            await using var fileStream = File.OpenRead(filePath);
            var content = new MultipartFormDataContent();
            var fileContent = new StreamContent(fileStream);

            var ext = Path.GetExtension(fileName).ToLowerInvariant();
            fileContent.Headers.ContentType =
                new System.Net.Http.Headers.MediaTypeHeaderValue(
                    ext == ".pdf" ? "application/pdf" : "image/png");

            if (categoryId.HasValue)
                content.Add(new StringContent(categoryId.Value.ToString()), "CategoryId");

            content.Add(fileContent, "File", fileName);
            content.Add(new StringContent("true"), "FromScanner");

            var endpoint = $"{mainApiBaseUrl.TrimEnd('/')}/api/files";
            _logger.LogInformation("Uploading scanned file to: {Endpoint}", endpoint);

            var response = await client.PostAsync(endpoint, content, ct);

            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(ct);
                string? fileId = null;

                try
                {
                    using var json = System.Text.Json.JsonDocument.Parse(body);
                    if (json.RootElement.TryGetProperty("fileId", out var prop))
                        fileId = prop.GetRawText().Trim('"');
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Could not parse fileId from upload response: {Body}", body);
                }

                return new ScanResult
                {
                    Success = true,
                    Message = "File scanned and uploaded successfully.",
                    FileName = fileName,
                    UploadedFileId = fileId
                };
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync(ct);
                _logger.LogWarning("Upload failed: {Status} {Error}", response.StatusCode, error);
                return new ScanResult
                {
                    Success = false,
                    Message = $"Upload failed with status {(int)response.StatusCode}.",
                    ErrorDetail = error
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Upload to main API failed.");
            return new ScanResult
            {
                Success = false,
                Message = "Upload failed due to a network error.",
                ErrorDetail = ex.Message
            };
        }
    }
    private static string BuildFileName(ScanRequest request)
    {
        if (!string.IsNullOrWhiteSpace(request.FileName))
            return request.FileName;

        var ext = request.OutputFormat == "PDF" ? "pdf" : "png";
        return $"scan_{DateTime.Now:yyyyMMdd_HHmmss}.{ext}";
    }
    private static void DeleteFiles(IEnumerable<string> paths)
    {
        foreach (var path in paths)
        {
            if (path is not null && File.Exists(path))
                try { File.Delete(path); } catch {}
        }
    }
    public void Dispose()
    {
        _scanningContext.Dispose();
    }
}