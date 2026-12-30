namespace DokuFilesManager.Contracts.Settings;

public class AppSettingResponse
{
    public string Key { get; set; } = default!;
    public string? Value { get; set; }
    public string? Description { get; set; }
    public bool IsEditable { get; set; }
    public bool IsSecret { get; set; }
    public bool IsPublic { get; set; }
    public DateTime UpdatedAt { get; set; }
}
