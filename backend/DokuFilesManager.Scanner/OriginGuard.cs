namespace DokuFilesManager.Scanner;

/// <summary>
/// Any website opened on this PC can send requests to localhost. This lets only the web app
/// through: the address in MainApi:BaseUrl and the extra ones in Cors:AllowedOrigins.
/// CORS alone only hides the answer from a website, the scan would still run.
/// </summary>
public static class OriginGuard
{
    private static readonly string[] LocalHosts = ["localhost", "127.0.0.1", "[::1]"];

    /// <summary>Reads the settings each time, so a changed file works without a restart.</summary>
    public static bool IsAllowed(IConfiguration config, string? origin)
    {
        var wanted = Normalize(origin);
        if (wanted is null) return false;

        var extra = config.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        return extra.Append(config["MainApi:BaseUrl"]).Any(address => Normalize(address) == wanted);
    }

    public static void UseOriginGuard(this WebApplication app) => app.Use(async (context, next) =>
    {
        var request = context.Request;

        // Another name that points to this PC (DNS rebinding) must not get in
        if (!LocalHosts.Contains(request.Host.Host, StringComparer.OrdinalIgnoreCase)
            || (request.Host.Port ?? 80) != context.Connection.LocalPort)
        {
            await Refuse(context, "This host name is not allowed.");
            return;
        }

        var origin = request.Headers.Origin.ToString();
        if (origin.Length == 0)
        {
            // Opening the status page in the browser sends no Origin. Browsers always send
            // one with a POST, so scanning without it is refused.
            if (!HttpMethods.IsGet(request.Method) && !HttpMethods.IsHead(request.Method))
            {
                await Refuse(context, "The Origin header is missing.");
                return;
            }
        }
        else if (!IsAllowed(app.Configuration, origin))
        {
            app.Logger.LogWarning(
                "Refused a request from {Origin}. If this is your web app, add it to Cors:AllowedOrigins in appsettings.Local.json.",
                origin.Length > 200 ? origin[..200] : origin);
            await Refuse(context, "This website is not allowed to use the scanner agent.");
            return;
        }
        else if (request.Headers["Access-Control-Request-Private-Network"] == "true")
        {
            // Browsers ask this before a page from the network may call localhost
            context.Response.Headers["Access-Control-Allow-Private-Network"] = "true";
        }

        await next();
    });

    private static Task Refuse(HttpContext context, string message)
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return context.Response.WriteAsJsonAsync(new { Message = message });
    }

    /// <summary>"HTTPS://Doku.example.com:443/files" becomes "https://doku.example.com".</summary>
    private static string? Normalize(string? address)
        => Uri.TryCreate(address?.Trim(), UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https"
            ? uri!.GetLeftPart(UriPartial.Authority)
            : null;
}
