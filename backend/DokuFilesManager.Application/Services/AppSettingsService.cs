using DokuFilesManager.Application.Abstraction;
using DokuFilesManager.Application.Extensions;
using DokuFilesManager.Contracts.Exceptions;
using DokuFilesManager.Contracts.Settings;
using DokuFilesManager.Domain.Entities;
using DokuFilesManager.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace DokuFilesManager.Application.Services;

public class AppSettingsService : IAppSettingsService
{
    private readonly DataContext _db;
    private readonly IMemoryCache _cache;
    private readonly IUserContext _userContext;

    /// <summary>Sent instead of a stored secret. Saving it back leaves the secret unchanged.</summary>
    private const string SecretMask = "********";
    private const string CacheKey = "app_settings_all";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(60);

    public AppSettingsService(DataContext db, IMemoryCache cache, IUserContext userContext)
    {
        _db = db;
        _cache = cache;
        _userContext = userContext;
    }

    public async Task<List<AppSettingResponse>> GetAllSettings(CancellationToken ct = default)
    {
        var dict = await GetCachedDictionary(ct);
        return dict.Values
            .OrderBy(s => s.Key)
            .Select(MapToResponse)
            .ToList();
    }

    public async Task<List<AppSettingResponse>> GetPublic(CancellationToken ct = default)
    {
        var dict = await GetCachedDictionary(ct);
        return dict.Values
            .Where(s => s.IsPublic)
            .OrderBy(s => s.Key)
            .Select(MapToResponse)
            .ToList();
    }

    public async Task<string?> GetValue(string key, CancellationToken ct = default)
    {
        var dict = await GetCachedDictionary(ct);
        return dict.TryGetValue(key, out var setting) ? setting.Value : null;
    }

    public async Task<bool> GetBool(string key, bool defaultValue = false, CancellationToken ct = default)
    {
        var raw = await GetValue(key, ct);
        if (raw is null) return defaultValue;
        return bool.TryParse(raw, out var result) ? result : defaultValue;
    }

    public async Task<int> GetInt(string key, int defaultValue = 0, CancellationToken ct = default)
    {
        var raw = await GetValue(key, ct);
        if (raw is null) return defaultValue;
        return int.TryParse(raw, out var result) ? result : defaultValue;
    }

    public async Task UpdateSettings(string key, UpdateAppSettingRequest request, CancellationToken ct = default)
    {
        var setting = await _db.app_settings.FirstOrDefaultAsync(s => s.Key == key, ct)
            ?? throw new KeyNotFoundException($"Setting '{key}' not found.");

        if (!setting.IsEditable)
            throw new AppException($"Setting '{key}' is not editable.");

        if (IsUnchangedSecret(setting, request.Value))
            return;

        setting.Value = request.Value;
        setting.UpdatedAt = DateTime.UtcNow;
        setting.UpdatedByUserId = _userContext.CurrentUserId;

        await _db.SaveChangesAsync(ct);

        InvalidateCache();
    }

    public async Task BulkUpdate(List<UpdateAppSettingRequest> requests, CancellationToken ct = default)
    {
        if (requests is null || requests.Count == 0)
            return;

        var requestKeys = requests.Select(r => r.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var allSettings = await _db.app_settings.ToListAsync(ct);
        var settings = allSettings.Where(s => requestKeys.Contains(s.Key)).ToList();

        var notFound = requestKeys.Except(settings.Select(s => s.Key), StringComparer.OrdinalIgnoreCase).ToArray();
        if (notFound.Length > 0)
            throw new KeyNotFoundException($"Settings not found: {string.Join(", ", notFound)}");

        var nonEditable = settings.Where(s => !s.IsEditable).Select(s => s.Key).ToArray();
        if (nonEditable.Length > 0)
            throw new AppException($"Settings are not editable: {string.Join(", ", nonEditable)}");

        var currentUserId = _userContext.CurrentUserId;
        var now = DateTime.UtcNow;

        foreach (var request in requests)
        {
            var setting = settings.First(s => string.Equals(s.Key, request.Key, StringComparison.OrdinalIgnoreCase));
            if (setting.Value == request.Value || IsUnchangedSecret(setting, request.Value))
                continue;

            setting.Value = request.Value;
            setting.UpdatedAt = now;
            setting.UpdatedByUserId = currentUserId;
        }

        await _db.SaveChangesAsync(ct);
        InvalidateCache();
    }

    public void InvalidateCache()
    {
        _cache.Remove(CacheKey);
    }

    // Private helpers
    private async Task<Dictionary<string, AppSetting>> GetCachedDictionary(CancellationToken ct)
    {
        if (_cache.TryGetValue(CacheKey, out Dictionary<string, AppSetting>? cached) && cached is not null)
            return cached;

        var settings = await _db.app_settings
            .AsNoTracking()
            .ToListAsync(ct);

        var dict = settings.ToDictionary(s => s.Key, StringComparer.OrdinalIgnoreCase);

        _cache.Set(CacheKey, dict, CacheDuration);

        return dict;
    }

    private static bool IsUnchangedSecret(AppSetting setting, string? value)
        => setting.IsSecret && value == SecretMask;

    private static AppSettingResponse MapToResponse(AppSetting s) => new()
    {
        Key = s.Key,
        Value = s.IsSecret && !string.IsNullOrEmpty(s.Value) ? SecretMask : s.Value,
        IsSecret = s.IsSecret,
        Description = s.Description,
        IsEditable = s.IsEditable,
        IsPublic = s.IsPublic,
        UpdatedAt = s.UpdatedAt
    };
}