using System.Net;

namespace DokuFilesManager.Contracts.Exceptions;

public class AppException : Exception
{
    public string Title { get; }
    public HttpStatusCode StatusCode { get; }
    public string ErrorCode { get; }
    public Dictionary<string, object>? Details { get; }

    public AppException(
        string message,
        HttpStatusCode statusCode = HttpStatusCode.BadRequest,
        string? errorCode = null,
        string? title = null,
        Dictionary<string, object>? details = null)
        : base(message)
    {
        Title = title ?? "Application Error";
        StatusCode = statusCode;
        ErrorCode = errorCode ?? $"ERR_{(int)statusCode}";
        Details = details;
    }

    public AppException(
        string message,
        Exception innerException,
        HttpStatusCode statusCode = HttpStatusCode.InternalServerError,
        string? errorCode = null,
        string? title = null)
        : base(message, innerException)
    {
        Title = title ?? "Application Error";
        StatusCode = statusCode;
        ErrorCode = errorCode ?? $"ERR_{(int)statusCode}";
    }
}