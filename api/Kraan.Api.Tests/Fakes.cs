using System.Data.Common;
using System.Net;
using Kraan.Api.Data;
using Kraan.Api.Storage;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Kraan.Api.Tests;

// A clock the test moves by hand.
public class FakeClock : TimeProvider
{
    public DateTimeOffset Now = new(2026, 6, 15, 12, 0, 0, TimeSpan.Zero);
    public override DateTimeOffset GetUtcNow() => Now;
}

public class FakeDbException() : DbException("secret server name in here");

// Stands in for the database and counts how often it is used.
public class FakeStore : IReportStore
{
    public readonly List<Report> Saved = [];
    public int SuburbLoads, ReportLoads, Adds;
    public Exception? LoadError;
    public Exception? AddError;
    public bool SaveBeforeAddError; // "the row went in, then the connection dropped"
    public TaskCompletionSource? HoldLoad; // set to make loading wait
    public TaskCompletionSource? HoldAdd;

    public async Task<List<Suburb>> LoadSuburbsAsync()
    {
        Interlocked.Increment(ref SuburbLoads);
        if (HoldLoad is not null) await HoldLoad.Task;
        if (LoadError is not null) throw LoadError;
        return [.. SeedSuburbs.All];
    }

    public Task<List<Report>> LoadReportsAsync(DateTimeOffset since)
    {
        Interlocked.Increment(ref ReportLoads);
        return Task.FromResult(Saved.Where(r => r.At >= since).OrderBy(r => r.At).ToList());
    }

    public async Task AddAsync(Report report)
    {
        Interlocked.Increment(ref Adds);
        if (HoldAdd is not null) await HoldAdd.Task;
        if (AddError is null || SaveBeforeAddError) Saved.Add(report);
        if (AddError is not null) throw AddError;
    }
}

// TestServer has no real network, so this sets the caller's IP from a test-only header.
public class FakeIpFilter : Microsoft.AspNetCore.Hosting.IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use((context, rest) =>
        {
            if (IPAddress.TryParse(context.Request.Headers["X-Test-Ip"], out var ip))
                context.Connection.RemoteIpAddress = ip;
            return rest(context);
        });
        next(app);
    };
}

// The real app, with the database and clock swapped for fakes.
public class ApiFactory(Dictionary<string, string>? settings = null) : WebApplicationFactory<Program>
{
    public readonly FakeStore Store = new();
    public readonly FakeClock Clock = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        foreach (var (key, value) in settings ?? []) builder.UseSetting(key, value);
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IReportStore>();
            services.AddSingleton<IReportStore>(Store);
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
            services.AddSingleton<Microsoft.AspNetCore.Hosting.IStartupFilter, FakeIpFilter>();
        });
    }
}
