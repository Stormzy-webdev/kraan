using System.Net;
using Kraan.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using static Kraan.Api.Tests.Http;

namespace Kraan.Api.Tests;

// A test that needs a real SQL Server. Without one it is skipped on a developer's PC,
// but on CI (CI=true) it runs and fails, so the pipeline can't silently miss these.
public sealed class SqlFactAttribute : FactAttribute
{
    public SqlFactAttribute()
    {
        if (string.IsNullOrEmpty(SqlDatabase.Server) && Environment.GetEnvironmentVariable("CI") != "true")
            Skip = "Set KRAAN_TEST_SQL to a SQL Server connection string to run the SQL tests.";
    }
}

// A throwaway database: made with the real migrations, dropped afterwards.
public class SqlDatabase : IAsyncLifetime
{
    public static string? Server => Environment.GetEnvironmentVariable("KRAAN_TEST_SQL");
    private string? _connection;

    public string Connection => _connection
        ?? throw new InvalidOperationException("KRAAN_TEST_SQL is not set, but CI=true requires the SQL tests.");

    public KraanDb Open() => new(new DbContextOptionsBuilder<KraanDb>()
        .UseSqlServer(Connection, KraanDb.ConfigureSql).Options);

    public async Task InitializeAsync()
    {
        if (string.IsNullOrEmpty(Server)) return;
        _connection = new SqlConnectionStringBuilder(Server) { InitialCatalog = $"KraanTest_{Guid.NewGuid():N}" }.ConnectionString;
        await using var db = Open();
        await db.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        if (_connection is null) return;
        await using var db = Open();
        await db.Database.EnsureDeletedAsync();
    }
}

// The whole app against that database.
public class SqlApiFactory(string connection) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ConnectionStrings:Kraan", connection);
}

public class SqlTests(SqlDatabase database) : IClassFixture<SqlDatabase>
{
    [SqlFact]
    public async Task Migrations_apply_and_seed_the_suburbs()
    {
        await using var db = database.Open();
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.False(db.Database.HasPendingModelChanges());
        Assert.Equal(SeedSuburbs.All.Length, await db.Suburbs.CountAsync());
    }

    [SqlFact]
    public async Task The_suburb_and_time_index_exists()
    {
        await using var db = database.Open();
        var columns = await db.Database.SqlQueryRaw<string>("""
            SELECT STRING_AGG(c.name, ',') WITHIN GROUP (ORDER BY ic.key_ordinal) AS Value
            FROM sys.indexes i
            JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
            JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
            WHERE i.name = 'IX_Reports_SuburbId_At'
            """).ToListAsync();
        Assert.Equal("SuburbId,At", columns.Single());
    }

    [SqlFact]
    public async Task A_report_survives_a_restart_and_only_the_hash_is_stored()
    {
        var device = NewDevice();
        string id;
        using (var api = new SqlApiFactory(database.Connection))
        {
            var client = api.CreateClient();
            var created = await client.Report(device, "parow");
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            id = (await created.Json()).GetProperty("id").GetString()!;
        }

        using var restarted = new SqlApiFactory(database.Connection);
        var again = restarted.CreateClient();
        var reports = await (await again.Send(HttpMethod.Get, "/api/reports", device)).Json();
        var report = reports.EnumerateArray().Single(r => r.GetProperty("id").GetString() == id);
        Assert.Equal(device, report.GetProperty("deviceId").GetString());
        // The 30 minute limit is rebuilt from the database too.
        Assert.Equal(HttpStatusCode.TooManyRequests, (await again.Report(device, "parow")).StatusCode);
        Assert.Equal(35, (await (await again.GetAsync("/api/suburbs")).Json()).GetArrayLength());
        Assert.Equal(1, (await (await again.GetAsync("/api/suburbs/parow/history")).Json()).GetProperty("outageCount").GetInt32());

        await using var db = database.Open();
        var stored = await db.Reports.SingleAsync(r => r.Id == Guid.Parse(id));
        Assert.Equal(64, stored.DeviceHash.Length);
        Assert.DoesNotContain(device, stored.DeviceHash);
    }
}
