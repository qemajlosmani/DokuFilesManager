namespace DokuFilesManager.Contracts.Settings;

public class UpdateAppSettingRequest
{
    public string Key { get; set; } = default!;
    public string? Value { get; set; }
}
