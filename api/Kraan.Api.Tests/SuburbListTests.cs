using System.Globalization;
using System.Text.RegularExpressions;
using Kraan.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Kraan.Api.Tests;

public class SuburbListTests
{
    // Walks up from the test's build folder to the repo's copy of suburbs.js.
    private static string SuburbsJs()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            var path = Path.Combine(folder.FullName, "src", "data", "suburbs.js");
            if (File.Exists(path)) return File.ReadAllText(path);
        }
        throw new FileNotFoundException("src/data/suburbs.js not found above the test folder");
    }

    [Fact]
    public void Matches_the_frontend_list()
    {
        var frontend = Regex.Matches(SuburbsJs(),
                @"id: '([^']+)', name: '([^']+)', city: '([^']+)', lat: (-?[\d.]+), lng: (-?[\d.]+)")
            .Select(m => (m.Groups[1].Value, m.Groups[2].Value, m.Groups[3].Value,
                double.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture),
                double.Parse(m.Groups[5].Value, CultureInfo.InvariantCulture)));

        Assert.Equal(35, SeedSuburbs.All.Length);
        Assert.Equal(frontend, SeedSuburbs.All.Select(s => (s.Id, s.Name, s.City, s.Lat, s.Lng)));
    }

    // Fails when the model changed but no migration was added. Needs no database.
    [Fact]
    public void Migrations_are_up_to_date()
    {
        using var db = new DesignTimeDbFactory().CreateDbContext([]);
        Assert.False(db.Database.HasPendingModelChanges());
    }
}
