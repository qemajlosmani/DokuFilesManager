using DokuFilesManager.Application.Abstraction;
using DokuFilesManager.Domain.Entities.File;
using DokuFilesManager.Domain.Enums;
using DokuFilesManager.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Threading.Channels;

namespace DokuFilesManager.API.Background;

public sealed class ExtractionWorker : BackgroundService
{
    private readonly Channel<int> _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ExtractionWorker> _logger;

    public ExtractionWorker(Channel<int> queue, IServiceScopeFactory scopeFactory, ILogger<ExtractionWorker> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        try
        {
            await foreach (var fileId in _queue.Reader.ReadAllAsync(ct))
            {
                try
                {
                    await using var scope = _scopeFactory.CreateAsyncScope();
                    await ProcessAsync(scope, fileId, ct);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Unhandled error in ExtractionWorker for file {FileId}", fileId);
                }
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("ExtractionWorker shutting down.");
        }
    }

    private async Task ProcessAsync(AsyncServiceScope scope, int fileId, CancellationToken ct)
    {
        var db = scope.ServiceProvider.GetRequiredService<DataContext>();
        var storage = scope.ServiceProvider.GetRequiredService<IStorageService>();
        var extractor = scope.ServiceProvider.GetRequiredService<ITextExtractionService>();

        var file = await db.files
            .Include(f => f.Content)
            .FirstOrDefaultAsync(f => f.FileId == fileId, ct);

        if (file is null || file.IsDeleted)
        {
            _logger.LogDebug("ExtractionWorker: file {FileId} is gone.", fileId);
            return;
        }

        // The same file can be queued twice, by the upload and by the retry job.
        if (file.ExtractionStatus is FileExtractionStatus.Completed or FileExtractionStatus.NotApplicable)
            return;

        file.ExtractionStatus = FileExtractionStatus.InProgress;
        file.ExtractionAttemptedAt = DateTime.UtcNow;
        file.ExtractionAttemptCount++;
        await db.SaveChangesAsync(ct);

        var absolutePath = storage.GetAbsolutePath(file.RelativePath);
        var result = await extractor.ExtractAsync(absolutePath, file.MimeType, ct);

        if (result.Success)
        {
            if (result.Text is not null)
            {
                if (file.Content is null)
                {
                    file.Content = new FileContent { FileId = file.FileId, ExtractedText = result.Text, ExtractedAt = DateTime.UtcNow };
                    db.file_contents.Add(file.Content);
                }
                else
                {
                    file.Content.ExtractedText = result.Text;
                    file.Content.ExtractedAt = DateTime.UtcNow;
                }

                file.ExtractionStatus = FileExtractionStatus.Completed;
            }
            else
            {
                file.ExtractionStatus = FileExtractionStatus.NotApplicable;
            }

            file.ExtractionErrorMessage = null;
        }
        else
        {
            file.ExtractionStatus = FileExtractionStatus.Failed;
            file.ExtractionErrorMessage = result.ErrorMessage is { Length: > 500 } message ? message[..500] : result.ErrorMessage;
        }

        await db.SaveChangesAsync(ct);
    }

}