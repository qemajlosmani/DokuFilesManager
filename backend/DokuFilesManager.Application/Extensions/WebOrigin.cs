using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace DokuFilesManager.Application.Extensions;

/// <summary>Works out the web app address that goes into the links in emails.</summary>
public static class WebOrigin
{
    /// <summary>
    /// The address from the settings, or null. For requests without a login this is the only safe
    /// source: Host and Origin come from the caller, so a stranger could request a password reset
    /// whose link leads to their own site.
    /// </summary>
    public static string? Configured(IConfiguration config)
        => Uri.TryCreate(config["App:PublicBaseUrl"]?.Trim(), UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https"
            ? uri!.AbsoluteUri.TrimEnd('/')
            : null;

    /// <summary>
    /// Only for endpoints that need a login. Without the setting it uses the address the
    /// signed-in person has opened, which a stranger cannot choose for them.
    /// </summary>
    public static string ForSignedInUser(HttpRequest? request, IConfiguration config)
    {
        var configured = Configured(config);
        if (configured is not null)
            return configured;

        if (request?.HttpContext.User.Identity?.IsAuthenticated != true)
            throw new InvalidOperationException("App:PublicBaseUrl is needed for requests without a login.");

        var origin = request.Headers.Origin.FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(origin) && IsKnown(origin, request, config))
            return origin.TrimEnd('/');

        return $"{request.Scheme}://{request.Host}";
    }

    public static bool IsAllowedOrigin(string origin, IConfiguration config)
    {
        var allowed = (config["Cors:AllowedOrigins"] ?? string.Empty)
            .Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return allowed.Length == 0
            ? Uri.TryCreate(origin, UriKind.Absolute, out var uri) && uri.IsLoopback
            : allowed.Any(a => string.Equals(a.TrimEnd('/'), origin.TrimEnd('/'), StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsKnown(string origin, HttpRequest request, IConfiguration config)
        => IsAllowedOrigin(origin, config)
           || (Uri.TryCreate(origin, UriKind.Absolute, out var uri)
               && string.Equals(uri.Authority, request.Host.Value, StringComparison.OrdinalIgnoreCase));
}
