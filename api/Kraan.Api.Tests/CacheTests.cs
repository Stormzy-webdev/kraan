using System.Net;
using Kraan.Api.Data;
using static Kraan.Api.Tests.Http;

namespace Kraan.Api.Tests;

public class CacheTests
{
    [Fact]
    public async Task Cooldown_ends_at_exactly_30_minutes()
    {
        using var api = new ApiFactory();
        var client = api.CreateClient();
        var device = NewDevice();
        Assert.Equal(HttpStatusCode.Created, (await client.Report(device)).StatusCode);

        api.Clock.Now += TimeSpan.FromMinutes(30) - TimeSpan.FromMilliseconds(1);
        var early = await client.Report(device);
        Assert.Equal(HttpStatusCode.TooManyRequests, early.StatusCode);
        var body = await early.Json();
        Assert.Equal("cooldown", body.GetProperty("error").GetString());
        Assert.Equal(1, body.GetProperty("waitMs").GetInt64());
        Assert.Equal(TimeSpan.FromSeconds(1), early.Headers.RetryAfter!.Delta);

        api.Clock.Now += TimeSpan.FromMilliseconds(1);
        Assert.Equal(HttpStatusCode.Created, (await client.Report(device)).StatusCode);
    }

    [Fact]
    public async Task Cooldown_is_per_device_and_per_suburb()
    {
        using var api = new ApiFactory();
        var client = api.CreateClient();
        var device = NewDevice();
        await client.Report(device);

        Assert.Equal(HttpStatusCode.Created, (await client.Report(device, "linden")).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await client.Report(NewDevice())).StatusCode);
        // The same ID written differently is still the same device.
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.Report(device.ToUpperInvariant())).StatusCode);
    }

    [Fact]
    public async Task Two_posts_at_once_from_one_device_only_one_is_accepted()
    {
        using var api = new ApiFactory();
        var client = api.CreateClient();
        var device = NewDevice();
        api.Store.HoldAdd = new TaskCompletionSource();

        Task<HttpResponseMessage>[] posts = [client.Report(device), client.Report(device)];
        await Task.Delay(100); // give both time to arrive while the first is still saving
        api.Store.HoldAdd.SetResult();
        var codes = (await Task.WhenAll(posts)).Select(r => r.StatusCode).Order().ToArray();

        Assert.Equal([HttpStatusCode.Created, HttpStatusCode.TooManyRequests], codes);
        Assert.Single(api.Store.Saved);
    }

    [Fact]
    public async Task Readers_do_not_wait_for_a_slow_write()
    {
        using var api = new ApiFactory();
        var client = api.CreateClient();
        await client.GetAsync("/api/reports");
        api.Store.HoldAdd = new TaskCompletionSource();
        var post = client.Report(NewDevice());

        var read = await client.GetAsync("/api/reports").WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(0, (await read.Json()).GetArrayLength()); // not visible until it is saved

        api.Store.HoldAdd.SetResult();
        Assert.Equal(HttpStatusCode.Created, (await post).StatusCode);
    }

    [Fact]
    public async Task Parallel_first_calls_load_once_and_later_reads_use_memory()
    {
        using var api = new ApiFactory();
        var client = api.CreateClient();
        api.Store.HoldLoad = new TaskCompletionSource();
        var calls = Enumerable.Range(0, 8).Select(_ => client.GetAsync("/api/reports")).ToArray();
        await Task.Delay(100);
        api.Store.HoldLoad.SetResult();
        await Task.WhenAll(calls);

        await client.GetAsync("/api/suburbs");
        await client.GetAsync("/api/suburbs/melville/history");
        await client.GetAsync("/api/reports?since=0");

        Assert.Equal((1, 1), (api.Store.SuburbLoads, api.Store.ReportLoads));
    }

    [Fact]
    public async Task Healthz_never_touches_the_store()
    {
        using var api = new ApiFactory();
        api.Store.LoadError = new FakeDbException();
        var response = await api.CreateClient().GetAsync("/healthz");

        Assert.Equal("ok", (await response.Json()).GetProperty("status").GetString());
        Assert.Equal((0, 0, 0), (api.Store.SuburbLoads, api.Store.ReportLoads, api.Store.Adds));
    }

    [Fact]
    public async Task A_failed_load_is_tried_again()
    {
        using var api = new ApiFactory();
        var client = api.CreateClient();
        api.Store.LoadError = new FakeDbException();
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync("/api/suburbs")).StatusCode);

        api.Store.LoadError = null;
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/suburbs")).StatusCode);
        Assert.Equal(2, api.Store.SuburbLoads);
    }

    [Fact]
    public async Task Calls_queued_behind_a_failing_load_fail_without_retrying_one_by_one()
    {
        using var api = new ApiFactory();
        var client = api.CreateClient();
        api.Store.LoadError = new FakeDbException();
        api.Store.HoldLoad = new TaskCompletionSource();
        var calls = Enumerable.Range(0, 5).Select(_ => client.GetAsync("/api/suburbs")).ToArray();
        await Task.Delay(100);
        api.Store.HoldLoad.SetResult();

        Assert.All(await Task.WhenAll(calls), r => Assert.Equal(HttpStatusCode.ServiceUnavailable, r.StatusCode));
        Assert.Equal(1, api.Store.SuburbLoads);
    }

    [Fact]
    public async Task A_failed_save_is_not_shown()
    {
        using var api = new ApiFactory();
        var client = api.CreateClient();
        var device = NewDevice();
        api.Store.AddError = new FakeDbException();
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.Report(device)).StatusCode);
        Assert.Equal(0, (await (await client.GetAsync("/api/reports")).Json()).GetArrayLength());

        api.Store.AddError = null;
        Assert.Equal(HttpStatusCode.Created, (await client.Report(device)).StatusCode);
    }

    [Fact]
    public async Task A_save_that_failed_after_storing_is_picked_up_before_the_next_write()
    {
        using var api = new ApiFactory();
        var client = api.CreateClient();
        var device = NewDevice();
        api.Store.AddError = new FakeDbException();
        api.Store.SaveBeforeAddError = true;
        await client.Report(device);

        api.Store.AddError = null;
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.Report(device)).StatusCode);
        Assert.Single(api.Store.Saved);
    }

    [Fact]
    public async Task Times_are_whole_milliseconds_and_never_go_backwards()
    {
        using var api = new ApiFactory();
        var client = api.CreateClient();
        api.Clock.Now = api.Clock.Now.AddTicks(1234);
        var first = (await (await client.Report(NewDevice())).Json()).GetProperty("at").GetInt64();

        api.Clock.Now -= TimeSpan.FromMinutes(5);
        var second = (await (await client.Report(NewDevice())).Json()).GetProperty("at").GetInt64();

        Assert.Equal(first, second);
        Assert.Equal(first, api.Store.Saved[0].At.ToUnixTimeMilliseconds());
        Assert.Equal(0, api.Store.Saved[0].At.Ticks % TimeSpan.TicksPerMillisecond);
    }

    [Fact]
    public async Task Reports_older_than_400_days_are_not_loaded()
    {
        using var api = new ApiFactory();
        foreach (var days in new[] { 401, 399 })
            api.Store.Saved.Add(new Report
            {
                Id = Guid.NewGuid(), SuburbId = "melville", Status = "no_water",
                At = api.Clock.Now.AddDays(-days), DeviceHash = new string('a', 64),
            });

        var reports = await (await api.CreateClient().GetAsync("/api/reports?since=0")).Json();
        Assert.Equal(1, reports.GetArrayLength());
    }
}
