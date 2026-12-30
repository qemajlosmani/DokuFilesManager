using Microsoft.AspNetCore.Http;

namespace DokuFilesManager.Infrastructure.Security;

public static class RefreshCookie
{
    private const string CookieName = "refresh_token";

    public static void Set(HttpResponse response, string value, TimeSpan ttl, bool crossSite, bool isHttps)
    {
        var opts = new CookieOptions
        {
            HttpOnly = true,
            SameSite = crossSite ? SameSiteMode.None : SameSiteMode.Lax,
            Secure = isHttps || crossSite, // browsers only accept SameSite=None on secure cookies
            Path = "/",
            Expires = DateTimeOffset.UtcNow.Add(ttl)
        };
        response.Cookies.Append(CookieName, value, opts);
    }

    public static string? Get(HttpRequest request)
        => request.Cookies.TryGetValue(CookieName, out var v) ? v : null;

    public static void Clear(HttpResponse response, bool crossSite, bool isHttps)
    {
        var opts = new CookieOptions
        {
            HttpOnly = true,
            SameSite = crossSite ? SameSiteMode.None : SameSiteMode.Lax,
            Secure = isHttps || crossSite, // browsers only accept SameSite=None on secure cookies
            Path = "/",
            Expires = DateTimeOffset.UtcNow.AddDays(-1)
        };
        response.Cookies.Delete(CookieName, opts);
    }
}