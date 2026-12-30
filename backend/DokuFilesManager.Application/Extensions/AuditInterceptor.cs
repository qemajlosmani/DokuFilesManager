using DokuFilesManager.Domain.Entities.Audit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace DokuFilesManager.Application.Extensions;

public sealed class AuditInterceptor : SaveChangesInterceptor
{
    private readonly List<AuditEntry> _pendingAudits = new();

    private readonly IUserContext _ctx;

    public AuditInterceptor(IUserContext ctx)
    {
        _ctx = ctx;
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        CaptureAuditEntries(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken ct = default)
    {
        CaptureAuditEntries(eventData.Context);
        return base.SavingChangesAsync(eventData, result, ct);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        WritePendingAudits(eventData.Context);
        return base.SavedChanges(eventData, result);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken ct = default)
    {
        await WritePendingAuditsAsync(eventData.Context, ct);
        return await base.SavedChangesAsync(eventData, result, ct);
    }

    private void CaptureAuditEntries(DbContext? context)
    {
        if (context is null)
            return;

        _pendingAudits.Clear();

        var entries = context.ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Where(e => e.Entity is not AuditLog)
            .Where(e => ShouldAudit(e.Entity))
            .ToList();

        foreach (var entry in entries)
        {
            var auditEntry = CreateAuditEntry(entry);
            if (auditEntry != null)
                _pendingAudits.Add(auditEntry);
        }
    }

    private void WritePendingAudits(DbContext? context)
    {
        if (context is null || _pendingAudits.Count == 0)
            return;

        var prevHash = GetLastAuditHash(context);

        foreach (var audit in _pendingAudits)
        {
            UpdateEntityId(audit);

            var auditLog = CreateAuditLog(audit, prevHash);
            context.Set<AuditLog>().Add(auditLog);

            prevHash = auditLog.Hash;
        }

        _pendingAudits.Clear();

        context.SaveChanges();
    }

    private async Task WritePendingAuditsAsync(DbContext? context, CancellationToken ct = default)
    {
        if (context is null || _pendingAudits.Count == 0)
            return;

        var prevHash = await GetLastAuditHashAsync(context, ct);

        foreach (var audit in _pendingAudits)
        {
            UpdateEntityId(audit);

            var auditLog = CreateAuditLog(audit, prevHash);
            await context.Set<AuditLog>().AddAsync(auditLog, ct);

            prevHash = auditLog.Hash;
        }

        _pendingAudits.Clear();
        await context.SaveChangesAsync(ct);
    }

    private void UpdateEntityId(AuditEntry audit)
    {
        if (audit.Entry != null)
        {
            var pkProperty = audit.Entry.Properties.FirstOrDefault(p => p.Metadata.IsPrimaryKey());
            if (pkProperty?.CurrentValue != null)
                audit.EntityId = pkProperty.CurrentValue.ToString();
        }
    }

    private AuditLog CreateAuditLog(AuditEntry audit, string? prevHash)
    {
        var auditLog = new AuditLog
        {
            UserId = _ctx.CurrentUserId,
            EntityName = audit.EntityType,
            EntityId = audit.EntityId,
            Action = audit.Action,
            BeforeJson = audit.Before != null ? JsonSerializer.Serialize(audit.Before) : null,
            AfterJson = audit.After != null ? JsonSerializer.Serialize(audit.After) : null,
            CreatedUtc = DateTime.UtcNow,
            PrevHash = prevHash,
            CorrelationId = null,
            RequestId = null,
            IpAddress = null,
            UserAgent = null,
            Hash = string.Empty
        };

        auditLog.Hash = CalculateHash(auditLog);
        return auditLog;
    }

    private static string? GetLastAuditHash(DbContext context)
    {
        return context.Set<AuditLog>()
            .OrderByDescending(x => x.Id)
            .Select(x => x.Hash)
            .FirstOrDefault();
    }

    private static async Task<string?> GetLastAuditHashAsync(DbContext context, CancellationToken ct)
    {
        return await context.Set<AuditLog>()
            .OrderByDescending(x => x.Id)
            .Select(x => x.Hash)
            .FirstOrDefaultAsync(ct);
    }

    private static string CalculateHash(AuditLog log)
    {
        var data = $"{log.UserId}|{log.EntityName}|{log.EntityId}|{log.Action}|{log.BeforeJson}|{log.AfterJson}|{log.CreatedUtc:O}|{log.PrevHash}";
        using var sha256 = SHA256.Create();
        var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(data));
        return Convert.ToHexString(bytes);
    }

    private static bool ShouldAudit(object entity)
    {
        var type = entity.GetType();

        if (type.Namespace?.Contains("Infrastructure") == true)
            return false;

        if (entity is Domain.Entities.Users.RefreshToken or
            Domain.Entities.Users.VerificationToken)
            return false;

        return true;
    }

    private AuditEntry? CreateAuditEntry(Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry entry)
    {
        var entityType = entry.Entity.GetType().Name;

        var action = entry.State switch
        {
            EntityState.Added => "Insert",
            EntityState.Modified => "Update",
            EntityState.Deleted => "Delete",
            _ => null
        };

        if (action is null)
            return null;

        var pkProperty = entry.Properties.FirstOrDefault(p => p.Metadata.IsPrimaryKey());
        var entityId = pkProperty?.CurrentValue?.ToString();

        object? before = null;
        object? after = null;

        if (entry.State == EntityState.Modified)
        {
            var changedProps = entry.Properties
                .Where(p => p.IsModified && !ShouldExcludeProperty(p.Metadata.Name))
                .ToList();

            if (changedProps.Any())
            {
                before = changedProps.ToDictionary(p => p.Metadata.Name, p => p.OriginalValue);
                after = changedProps.ToDictionary(p => p.Metadata.Name, p => p.CurrentValue);
            }
        }
        else if (entry.State == EntityState.Added)
        {
            after = entry.Properties
                .Where(p => !ShouldExcludeProperty(p.Metadata.Name))
                .ToDictionary(p => p.Metadata.Name, p => p.CurrentValue);
        }
        else if (entry.State == EntityState.Deleted)
        {
            before = entry.Properties
                .Where(p => !ShouldExcludeProperty(p.Metadata.Name))
                .ToDictionary(p => p.Metadata.Name, p => p.OriginalValue);
        }

        // Keep the fact that a secret setting changed, but not its value.
        if (entry.Entity is Domain.Entities.AppSetting setting && setting.IsSecret)
        {
            foreach (var values in new[] { before, after }.OfType<Dictionary<string, object?>>())
                if (values.ContainsKey(nameof(setting.Value))) values[nameof(setting.Value)] = "***";
        }

        return new AuditEntry
        {
            CreatedUtc = DateTime.UtcNow,
            EntityType = entityType,
            EntityId = entityId,
            Action = action,
            Before = before,
            After = after,
            Entry = entry
        };
    }

    private static bool ShouldExcludeProperty(string propertyName)
    {
        var excludedProps = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Password",
            "MfaSecret",
            "ExtractedText",
            "PasswordHash",
            "PasswordSalt",
            "Salt",
            "TokenHash",
            "CreatedAtUtc",
            "ModifiedAtUtc",
            "CreatedByUserId",
            "ModifiedByUserId",
            "Version"
        };

        return excludedProps.Contains(propertyName);
    }

    private class AuditEntry
    {
        public string EntityType { get; set; } = string.Empty;
        public string? EntityId { get; set; }
        public string Action { get; set; } = string.Empty;
        public object? Before { get; set; }
        public object? After { get; set; }
        public DateTimeOffset CreatedUtc { get; set; }
        public Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry? Entry { get; set; }
    }
}

public interface IUserContext
{
    int? CurrentUserId { get; }
}
