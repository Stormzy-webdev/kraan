using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Kraan.Api.Data;

// Only used by the dotnet-ef tool. Creating a migration never connects, so the server
// name is fake. To apply migrations, pass the real one: dotnet ef database update --connection "..."
public class DesignTimeDbFactory : IDesignTimeDbContextFactory<KraanDb>
{
    public KraanDb CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<KraanDb>()
            .UseSqlServer("Server=design-time-never-connects;Database=Kraan", KraanDb.ConfigureSql)
            .Options;
        return new KraanDb(options);
    }
}
