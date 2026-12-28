using System.Net;
using System.Net.Sockets;
using System.Threading.RateLimiting;
using Kraan.Api.Endpoints;

namespace Kraan.Api;

// Limits how often one network can POST. The per-device 30 minute rule is easy to dodge by
// making up new device IDs, so this caps what one connection can send.
public static class RateLimits
{
    public const string Posts = "posts";

    public static void AddKraanRateLimits(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.AddPolicy(Posts, context =>
            {
                // Kept generous: mobile networks put many people behind one IP address.
                var limit = context.RequestServices.GetRequiredService<IConfiguration>()
                    .GetValue("RateLimit:PostsPer10Minutes", 30);
                return RateLimitPartition.GetFixedWindowLimiter(
                    PartitionKey(context.Connection.RemoteIpAddress),
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = limit, Window = TimeSpan.FromMinutes(10) });
            });

            options.OnRejected = async (rejected, _) =>
            {
                if (!rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var wait))
                    wait = TimeSpan.FromMinutes(10);
                var response = rejected.HttpContext.Response;
                response.StatusCode = 429;
                response.Headers.RetryAfter = Math.Ceiling(wait.TotalSeconds).ToString("0");
                await response.WriteAsJsonAsync(new ApiError(
                    "too_many_requests", "Too many reports from your network. Try again later.",
                    (long)wait.TotalMilliseconds));
            };
        });
    }

    // IPv6 users usually get a whole /64 block of addresses, so count the block as one.
    public static string PartitionKey(IPAddress? ip)
    {
        if (ip is null) return "unknown";
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        if (ip.AddressFamily != AddressFamily.InterNetworkV6) return ip.ToString();
        return Convert.ToHexString(ip.GetAddressBytes(), 0, 8) + "/64";
    }
}
