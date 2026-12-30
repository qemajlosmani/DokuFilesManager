using DokuFilesManager.Domain.Enums;
using DokuFilesManager.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Threading.Channels;

namespace DokuFilesManager.API.Background;

public sealed class ExtractionRetryJob : BackgroundService
{
    private const int MaxAttempts = 3;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly Channel<int> _queue;
    private readonly ILogger<ExtractionRetryJob> _logger;

    public ExtractionRetryJob(IServiceScopeFactory scopeFactory, Channel<int> queue, ILogger<ExtractionRetryJob> logger)
    {
        _scopeFactory = scopeFactory;
        _queue = queue;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        // The queue lives in memory, so the first sweep picks up what was waiting before a restart.
        await Task.Delay(TimeSpan.FromSeconds(10), ct);

        while (!ct.IsCancellationRequested)
        {
            try
            {
                await SweepAsync(ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Looking for files to extract failed; trying again later.");
            }

            await Task.Delay(TimeSpan.FromMinutes(30), ct);
        }
    }

    private async Task SweepAsync(CancellationToken ct)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DataContext>();

        var stuckCutoff = DateTime.UtcNow.AddMinutes(-10);

        var retryIds = await db.files
            .AsNoTracking()
            .Where(f => !f.IsDeleted && (
                f.ExtractionStatus == FileExtractionStatus.Pending ||
                (f.ExtractionStatus == FileExtractionStatus.Failed && f.ExtractionAttemptCount < MaxAttempts) ||
                (f.ExtractionStatus == FileExtractionStatus.InProgress && f.ExtractionAttemptedAt < stuckCutoff)
            ))
            .Select(f => f.FileId)
            .ToListAsync(ct);

        foreach (var id in retryIds)
            await _queue.Writer.WriteAsync(id, ct);
    }
}