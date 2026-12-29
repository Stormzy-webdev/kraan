using System.Security.Cryptography;
using System.Text;

namespace Kraan.Api.Endpoints;

// The caller's random device ID. It comes in a header, never in the URL, because URLs get logged.
public record DeviceId(string Value, string Hash)
{
    public const string Header = "X-Device-Id";

    /// <summary>Null if the header is missing or isn't a GUID.</summary>
    public static DeviceId? From(HttpRequest request)
    {
        if (!Guid.TryParse(request.Headers[Header].ToString(), out var guid)) return null;

        // One spelling (lowercase with dashes), so the same ID always gives the same hash.
        var value = guid.ToString();

        // No salt needed: salts protect guessable secrets like passwords. A random GUID has
        // 122 random bits, far too many to guess or to precompute a table for.
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
        return new DeviceId(value, hash);
    }
}
