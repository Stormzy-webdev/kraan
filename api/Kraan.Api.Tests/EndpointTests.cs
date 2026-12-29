using System.Net;
using System.Security.Cryptography;
using System.Text;
using Kraan.Api.Data;
using static Kraan.Api.Tests.Http;

namespace Kraan.Api.Tests;

public class EndpointTests
{
    private static Report Stored(ApiFactory api, TimeSpan ago, string suburb = "melville", string status = "no_water") =>
        new() { Id = Guid.NewGuid(), SuburbId = suburb, Status = status, At = api.Clock.Now - ago, DeviceHash = new string('a', 64) };

    [Fact]
    public async Task Suburbs_use_camel_case()
    {
        using var api = new ApiFactory();
        var suburbs = await (await api.CreateClient().GetAsync("/api/suburbs")).Json();
        Assert.Equal(35, suburbs.GetArrayLength());
        var names = suburbs[0].EnumerateObject().Select(p => p.Name);
        Assert.Equal(["id", "name", "city", "lat", "lng"], names);
    }

    [Fact]
    public async Task Post_returns_201_with_the_report()
    {
        using var api = new ApiFactory();
        var device = NewDevice();
        var response = await api.CreateClient().Report(device);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var report = await response.Json();
        Assert.Equal(["id", "suburbId", "status", "at", "deviceId"], report.EnumerateObject().Select(p => p.Name));
        Assert.Equal(api.Clock.Now.ToUnixTimeMilliseconds(), report.GetProperty("at").GetInt64());
        Assert.Equal(device, report.GetProperty("deviceId").GetString());
    }

    [Fact]
    public async Task Device_ids_and_hashes_never_reach_other_callers()
    {
        using var api = new ApiFactory();
        var client = api.CreateClient();
        var mine = NewDevice();
        var theirs = NewDevice();
        await client.Report(mine);
        await client.Report(theirs);
        var hashes = api.Store.Saved.Select(r => r.DeviceHash).ToList();

        foreach (var caller in new[] { null, "not-a-guid", NewDevice(), mine })
        foreach (var url in new[] { "/api/reports", "/api/reports?since=0", "/api/suburbs/melville/history" })
        {
            var json = await (await client.Send(HttpMethod.Get, url, caller)).Content.ReadAsStringAsync();
            Assert.DoesNotContain(theirs, json, StringComparison.OrdinalIgnoreCase);
            if (caller != mine) Assert.DoesNotContain(mine, json, StringComparison.OrdinalIgnoreCase);
            Assert.All(hashes, hash => Assert.DoesNotContain(hash, json, StringComparison.OrdinalIgnoreCase));
        }

        var own = await (await client.Send(HttpMethod.Get, "/api/reports", mine)).Json();
        Assert.Equal([mine, null], own.EnumerateArray().Select(r => r.GetProperty("deviceId").GetString()));
    }

    [Fact]
    public async Task Only_the_hash_of_the_device_id_is_stored()
    {
        using var api = new ApiFactory();
        var device = NewDevice();
        await api.CreateClient().Report(device.ToUpperInvariant());

        var expected = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(device)));
        Assert.Equal(expected, api.Store.Saved.Single().DeviceHash);
    }

    [Fact]
    public async Task Since_is_inclusive_and_results_are_oldest_first()
    {
        using var api = new ApiFactory();
        api.Store.Saved.AddRange([Stored(api, TimeSpan.FromHours(1)), Stored(api, TimeSpan.FromHours(3)), Stored(api, TimeSpan.FromHours(2))]);
        var since = api.Clock.Now.AddHours(-2).ToUnixTimeMilliseconds();

        var response = await api.CreateClient().GetAsync($"/api/reports?since={since}");
        var times = (await response.Json()).EnumerateArray().Select(r => r.GetProperty("at").GetInt64()).ToArray();

        Assert.Equal([since, api.Clock.Now.AddHours(-1).ToUnixTimeMilliseconds()], times);
        Assert.Equal("no-store", response.Headers.CacheControl!.ToString());
    }

    [Fact]
    public async Task Without_since_gives_30_days_plus_all_of_a_running_outage()
    {
        using var api = new ApiFactory();
        // melville has been dry for 40 days, with a report every 2 days.
        for (var day = 40; day >= 0; day -= 2) api.Store.Saved.Add(Stored(api, TimeSpan.FromDays(day)));
        // linden had an outage 40 days ago which is over.
        api.Store.Saved.Add(Stored(api, TimeSpan.FromDays(40), "linden"));
        api.Store.Saved.Add(Stored(api, TimeSpan.FromDays(39), "linden", "restored"));

        var reports = await (await api.CreateClient().GetAsync("/api/reports")).Json();

        Assert.Equal(21, reports.GetArrayLength());
        Assert.All(reports.EnumerateArray(), r => Assert.Equal("melville", r.GetProperty("suburbId").GetString()));
    }

    [Fact]
    public async Task Without_since_gives_all_of_a_long_outage_that_ended_today()
    {
        using var api = new ApiFactory();
        for (var day = 40; day >= 2; day -= 2) api.Store.Saved.Add(Stored(api, TimeSpan.FromDays(day)));
        api.Store.Saved.Add(Stored(api, TimeSpan.FromHours(1), "melville", "restored"));

        var reports = await (await api.CreateClient().GetAsync("/api/reports")).Json();

        Assert.Equal(21, reports.GetArrayLength()); // or "back on after 40 days" would say 30
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("-1")]
    [InlineData("1.5")]
    [InlineData("999999999999999999")]
    [InlineData("")]
    public async Task Bad_since_is_400(string since)
    {
        using var api = new ApiFactory();
        var response = await api.CreateClient().GetAsync($"/api/reports?since={since}");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("bad_since", (await response.Json()).GetProperty("error").GetString());
    }

    [Theory]
    [InlineData("""{"suburbId":"nowhere","status":"no_water"}""", 404, "unknown_suburb")]
    [InlineData("""{"status":"no_water"}""", 404, "unknown_suburb")]
    [InlineData("""{"suburbId":"melville","status":"flooded"}""", 400, "unknown_status")]
    [InlineData("""{"suburbId":"melville"}""", 400, "unknown_status")]
    [InlineData("""{"suburbId":""", 400, "bad_request")]
    [InlineData("""{"suburbId":5,"status":"no_water"}""", 400, "bad_request")]
    [InlineData("null", 400, "bad_request")]
    public async Task Bad_posts_get_a_clear_error(string body, int status, string error)
    {
        using var api = new ApiFactory();
        var response = await api.CreateClient().Send(HttpMethod.Post, "/api/reports", NewDevice(), body);

        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal(error, (await response.Json()).GetProperty("error").GetString());
        Assert.Empty(api.Store.Saved);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("abc")]
    public async Task Post_without_a_valid_device_id_is_400(string? device)
    {
        using var api = new ApiFactory();
        var response = await api.CreateClient().Send(HttpMethod.Post, "/api/reports", device,
            new { suburbId = "melville", status = "no_water" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("missing_device", (await response.Json()).GetProperty("error").GetString());
    }

    [Fact]
    public async Task History_has_the_documented_shape()
    {
        using var api = new ApiFactory();
        api.Store.Saved.Add(Stored(api, TimeSpan.FromHours(2)));
        var client = api.CreateClient();

        var history = await (await client.GetAsync("/api/suburbs/melville/history")).Json();
        Assert.Equal(["suburbId", "year", "outageCount", "totalMs", "outages"], history.EnumerateObject().Select(p => p.Name));
        Assert.Equal(7_200_000, history.GetProperty("totalMs").GetInt64());
        var outage = history.GetProperty("outages")[0];
        Assert.Equal(["startedAt", "endedAt", "durationMs", "reportCount", "endedBy"], outage.EnumerateObject().Select(p => p.Name));
        Assert.Equal(System.Text.Json.JsonValueKind.Null, outage.GetProperty("endedAt").ValueKind);

        var unknown = await client.GetAsync("/api/suburbs/nowhere/history");
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal("unknown_suburb", (await unknown.Json()).GetProperty("error").GetString());
    }

    [Theory]
    [InlineData(true, HttpStatusCode.ServiceUnavailable, "unavailable")]
    [InlineData(false, HttpStatusCode.InternalServerError, "server_error")]
    public async Task Failures_are_json_without_internals(bool database, HttpStatusCode status, string error)
    {
        using var api = new ApiFactory();
        api.Store.LoadError = database ? new FakeDbException() : new InvalidOperationException("secret server name in here");
        var response = await api.CreateClient().GetAsync("/api/reports");

        Assert.Equal(status, response.StatusCode);
        var text = await response.Content.ReadAsStringAsync();
        Assert.Contains($"\"error\":\"{error}\"", text);
        Assert.DoesNotContain("secret", text);
    }
}
