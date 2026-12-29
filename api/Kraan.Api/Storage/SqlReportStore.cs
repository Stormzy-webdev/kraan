using Kraan.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Kraan.Api.Storage;

// The Entity Framework version of the store. A DbContext is cheap and not thread safe,
// so each call makes its own.
public class SqlReportStore(IDbContextFactory<KraanDb> dbFactory) : IReportStore
{
    public async Task<List<Suburb>> LoadSuburbsAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.Suburbs.AsNoTracking().OrderBy(s => s.City).ThenBy(s => s.Name).ToListAsync();
    }

    public async Task<List<Report>> LoadReportsAsync(DateTimeOffset since)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.Reports.AsNoTracking().Where(r => r.At >= since).OrderBy(r => r.At).ToListAsync();
    }

    public async Task AddAsync(Report report)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        db.Reports.Add(report);
        await db.SaveChangesAsync();
    }
}
