using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Kraan.Api.Data;

public class KraanDb(DbContextOptions<KraanDb> options) : DbContext(options)
{
    public DbSet<Suburb> Suburbs => Set<Suburb>();
    public DbSet<Report> Reports => Set<Report>();

    // Shared by the running app and the migration tool, so both cope with a sleeping database.
    public static void ConfigureSql(SqlServerDbContextOptionsBuilder sql)
    {
        // The free Azure SQL database pauses when idle. The first calls after that fail
        // (error 40613) and it can take about a minute to wake, so keep retrying that long.
        sql.EnableRetryOnFailure(maxRetryCount: 7, maxRetryDelay: TimeSpan.FromSeconds(15), errorNumbersToAdd: null);
        sql.CommandTimeout(30); // seconds
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Suburb>(suburb =>
        {
            suburb.Property(s => s.Id).HasMaxLength(50);
            suburb.Property(s => s.Name).HasMaxLength(100);
            suburb.Property(s => s.City).HasMaxLength(20);
            suburb.HasData(SeedSuburbs.All);
        });

        model.Entity<Report>(report =>
        {
            // The API makes the ID itself, the database must not generate one.
            report.Property(r => r.Id).ValueGeneratedNever();
            report.Property(r => r.SuburbId).HasMaxLength(50);
            report.Property(r => r.Status).HasMaxLength(20);
            report.Property(r => r.DeviceHash).HasColumnType("char(64)"); // a SHA-256 is always 64 characters
            // Refuse to delete a suburb that has reports: they are the outage record.
            report.HasOne<Suburb>().WithMany().HasForeignKey(r => r.SuburbId).OnDelete(DeleteBehavior.Restrict);
            // "This suburb's reports in time order" is how reports are looked at (history,
            // cooldown, ad-hoc queries). With this index SQL Server needn't scan every report.
            report.HasIndex(r => new { r.SuburbId, r.At });
        });
    }
}
