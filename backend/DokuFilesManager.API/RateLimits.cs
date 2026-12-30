using DokuFilesManager.API.Middlewares;
using Microsoft.AspNetCore.RateLimiting;
using System.Net;
using System.Net.Sockets;
using System.Threading.RateLimiting;

namespace DokuFilesManager.API;

/// <summary>
/// Limits per client address against guessing. nginx adds the real address as the last entry of
/// X-Forwarded-For. Behind Docker's own network or another proxy several people can share one
/// address, so the limits leave room for a small team.
/// </summary>
public static class RateLimits
{
    /// <summary>Password and authenticator code: 20 per minute.</summary>
    public const string Login = "login";

    /// <summary>Reset and activation links: 10 in 15 minutes.</summary>
    public const string Links = "links";

    public static IServiceCollection AddRateLimits(this IServiceCollection services) => services.AddRateLimiter(options =>
    {
        options.AddPolicy(Login, context => PerAddress(context, 20, TimeSpan.FromMinutes(1)));
        options.AddPolicy(Links, context => PerAddress(context, 10, TimeSpan.FromMinutes(15)));

        options.OnRejected = async (rejected, ct) =>
        {
            const int code = StatusCodes.Status429TooManyRequests;
            rejected.HttpContext.Response.StatusCode = code;
            await rejected.HttpContext.Response.WriteAsJsonAsync(ErrorHandlingMiddleware.CreateError(
                "Too many attempts", "Too many attempts. Please wait a few minutes and try again.", code), ct);
        };
    });

    private static RateLimitPartition<string> PerAddress(HttpContext context, int permits, TimeSpan window)
        => RateLimitPartition.GetSlidingWindowLimiter(ClientKey(context.Connection.RemoteIpAddress), _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = permits,
            Window = window,
            SegmentsPerWindow = 5
        });

    private static string ClientKey(IPAddress? address)
    {
        if (address is null) return "unknown";
        if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
        if (address.AddressFamily != AddressFamily.InterNetworkV6) return address.ToString();

        // One IPv6 connection usually owns a whole /64 network
        return Convert.ToHexString(address.GetAddressBytes(), 0, 8);
    }
}
