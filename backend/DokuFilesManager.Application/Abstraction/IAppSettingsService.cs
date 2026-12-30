using DokuFilesManager.Contracts.Settings;

namespace DokuFilesManager.Application.Abstraction;

public interface IAppSettingsService
{
    Task<List<AppSettingResponse>> GetAllSettings(CancellationToken ct = default);
    Task<List<AppSettingResponse>> GetPublic(CancellationToken ct = default);
    Task<string?> GetValue(string key, CancellationToken ct = default);
    Task<bool> GetBool(string key, bool defaultValue = false, CancellationToken ct = default);
    Task<int> GetInt(string key, int defaultValue = 0, CancellationToken ct = default);
    Task UpdateSettings(string key, UpdateAppSettingRequest request, CancellationToken ct = default);
    Task BulkUpdate(List<UpdateAppSettingRequest> requests, CancellationToken ct = default);
    void InvalidateCache();
}