namespace DokuFilesManager.Contracts.Common;

public sealed class GeneralResponse
{
    public string Message { get; init; } = default!;
    public string? Reference { get; init; }

    public GeneralResponse(string message, string? reference = null)
    {
        Message = message;
        Reference = reference;
    }
}