using System.Net;
using static Kraan.Api.Tests.Http;

namespace Kraan.Api.Tests;

// Rate limit by IP, forwarded headers and CORS.
public class NetworkTests
{
    private const string Site = "http://localhost:5173";

    private static ApiFactory Limited(bool onAppService = false)
    {
        var settings = new Dictionary<string, string> { ["RateLimit:PostsPer10Minutes"] = "2" };
        if (onAppService) settings["WEBSITE_SITE_NAME"] = "kraan-test";
        return new ApiFactory(settings);
    }

    private static async Task<HttpStatusCode> Post(HttpClient client, string header, string ip) =>
        (await client.Report(NewDevice(), headers: (header, ip))).StatusCode;

    [Fact]
    public async Task Too_many_posts_from_one_ip_are_refused()
    {
        using var api = Limited();
        var client = api.CreateClient();
        await Post(client, "X-Test-Ip", "203.0.113.1");
        await Post(client, "X-Test-Ip", "203.0.113.1");

        var third = await client.Report(NewDevice(), headers: [("X-Test-Ip", "203.0.113.1"), ("Origin", Site)]);
        Assert.Equal(HttpStatusCode.TooManyRequests, third.StatusCode);
        Assert.Equal(Site, third.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.NotNull(third.Headers.RetryAfter);
        var body = await third.Json();
        Assert.Equal("too_many_requests", body.GetProperty("error").GetString());
        Assert.True(body.GetProperty("waitMs").GetInt64() > 0);

        // Someone else, and reading, are not affected.
        Assert.Equal(HttpStatusCode.Created, await Post(client, "X-Test-Ip", "203.0.113.2"));
        var read = await client.Send(HttpMethod.Get, "/api/reports", headers: ("X-Test-Ip", "203.0.113.1"));
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
    }

    [Fact]
    public async Task Ipv6_addresses_in_one_64_block_share_a_limit()
    {
        using var api = Limited();
        var client = api.CreateClient();
        await Post(client, "X-Test-Ip", "2001:db8:1:1::1");
        await Post(client, "X-Test-Ip", "2001:db8:1:1:ffff::2");

        Assert.Equal(HttpStatusCode.TooManyRequests, await Post(client, "X-Test-Ip", "2001:db8:1:1::3"));
        Assert.Equal(HttpStatusCode.Created, await Post(client, "X-Test-Ip", "2001:db8:1:2::1"));
    }

    [Fact]
    public async Task Forwarded_header_is_ignored_off_app_service()
    {
        using var api = Limited();
        var client = api.CreateClient();
        await Post(client, "X-Forwarded-For", "203.0.113.1");
        await Post(client, "X-Forwarded-For", "203.0.113.2");

        Assert.Equal(HttpStatusCode.TooManyRequests, await Post(client, "X-Forwarded-For", "203.0.113.3"));
    }

    [Fact]
    public async Task On_app_service_only_the_last_forwarded_address_counts()
    {
        using var api = Limited(onAppService: true);
        var client = api.CreateClient();
        // The caller invents the first entry; Azure appends the real one (with a port).
        await Post(client, "X-Forwarded-For", "198.51.100.1, 203.0.113.9:1111");
        await Post(client, "X-Forwarded-For", "198.51.100.2, 203.0.113.9:2222");

        Assert.Equal(HttpStatusCode.TooManyRequests, await Post(client, "X-Forwarded-For", "198.51.100.3, 203.0.113.9:3333"));
        Assert.Equal(HttpStatusCode.Created, await Post(client, "X-Forwarded-For", "198.51.100.3, 203.0.113.10:3333"));
    }

    private static Task<HttpResponseMessage> Preflight(HttpClient client, string origin) =>
        client.Send(HttpMethod.Options, "/api/reports", headers:
            [("Origin", origin), ("Access-Control-Request-Method", "POST"),
             ("Access-Control-Request-Headers", "content-type,x-device-id")]);

    [Fact]
    public async Task Cors_allows_the_listed_site()
    {
        using var api = new ApiFactory();
        var response = await Preflight(api.CreateClient(), Site);

        Assert.Equal(Site, response.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Contains("x-device-id", response.Headers.GetValues("Access-Control-Allow-Headers").Single());
        Assert.Equal("3600", response.Headers.GetValues("Access-Control-Max-Age").Single());
    }

    [Fact]
    public async Task Cors_refuses_other_sites()
    {
        using var api = new ApiFactory();
        var client = api.CreateClient();

        Assert.False((await Preflight(client, "https://evil.example")).Headers.Contains("Access-Control-Allow-Origin"));
        var get = await client.Send(HttpMethod.Get, "/api/suburbs", headers: ("Origin", "https://evil.example"));
        Assert.False(get.Headers.Contains("Access-Control-Allow-Origin"));

        // The listed site may also read the server's time.
        var allowed = await client.Send(HttpMethod.Get, "/api/suburbs", headers: ("Origin", Site));
        Assert.Equal("Date", allowed.Headers.GetValues("Access-Control-Expose-Headers").Single());
    }

    [Theory]
    [InlineData(true, HttpStatusCode.ServiceUnavailable)]
    [InlineData(false, HttpStatusCode.InternalServerError)]
    public async Task Errors_still_carry_cors_headers(bool database, HttpStatusCode status)
    {
        using var api = new ApiFactory();
        api.Store.LoadError = database ? new FakeDbException() : new InvalidOperationException();
        var response = await api.CreateClient().Send(HttpMethod.Get, "/api/reports", headers: ("Origin", Site));

        Assert.Equal(status, response.StatusCode);
        Assert.Equal(Site, response.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }
}
