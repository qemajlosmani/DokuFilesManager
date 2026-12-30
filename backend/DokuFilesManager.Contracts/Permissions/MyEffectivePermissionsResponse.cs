namespace DokuFilesManager.Contracts.Permissions;

public class MyEffectivePermissionsResponse
{
    public IReadOnlyList<PermissionTaskView> Tasks { get; set; }
    public DateTimeOffset AsOfUtc { get; set; }

    public MyEffectivePermissionsResponse(
        IReadOnlyList<PermissionTaskView> tasks,
        DateTimeOffset asOfUtc)
    {
        Tasks = tasks;
        AsOfUtc = asOfUtc;
    }
}