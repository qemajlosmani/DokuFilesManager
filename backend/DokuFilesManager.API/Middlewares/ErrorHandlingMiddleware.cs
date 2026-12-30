using DokuFilesManager.Contracts.Exceptions;
using System.Net;
using System.Security.Authentication;
using System.Text.Json;

namespace DokuFilesManager.API.Middlewares;

public sealed class ErrorHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ErrorHandlingMiddleware> _logger;

    public ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task Invoke(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            // The browser went away; there is nobody to answer and nothing went wrong.
            if (ex is OperationCanceledException && context.RequestAborted.IsCancellationRequested)
                return;

            ErrorResponse error = ex switch
            {
                AppException e => CreateError("Error Occurred", e.Message, (int)e.StatusCode),
                KeyNotFoundException or FileNotFoundException =>
                    CreateError("Not Found", ex.Message, (int)HttpStatusCode.NotFound),
                NotauthorizedException => CreateError("Forbidden", ex.Message, (int)HttpStatusCode.Forbidden),
                BadHttpRequestException e => CreateError("Error Occurred", e.Message, e.StatusCode),
                UnauthorizedAccessException or AuthenticationException =>
                    CreateError("Unauthorized", ex.Message, (int)HttpStatusCode.Unauthorized),
                _ => CreateError("Error Occurred", "Something went wrong on the server. Please try again.",
                    (int)HttpStatusCode.InternalServerError)
            };

            if (error.ErrorCode >= 500)
                _logger.LogError(ex, "Unhandled exception. Path: {Path}", context.Request.Path);
            else
                _logger.LogInformation("Request to {Path} refused ({Code}): {Message}", context.Request.Path, error.ErrorCode, error.Message);

            if (context.Response.HasStarted)
                throw;

            if (error.ErrorCode == (int)HttpStatusCode.Unauthorized)
            {
                context.Response.Headers["WWW-Authenticate"] = "Bearer";
            }

            await WriteJsonAsync(context, error);
        }
    }

    private static async Task WriteJsonAsync(HttpContext context, ErrorResponse error)
    {
        context.Response.StatusCode = error.ErrorCode;
        context.Response.ContentType = "application/json";
        var json = JsonSerializer.Serialize(error, JsonSerializerOptions.Web);
        await context.Response.WriteAsync(json);
    }

    public static ErrorResponse CreateError(string title, string message, int errorCode)
    {
        return new ErrorResponse
        {
            Title = title,
            Message = message,
            ErrorCode = errorCode
        };
    }
}
