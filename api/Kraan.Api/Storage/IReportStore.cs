using Kraan.Api.Data;

namespace Kraan.Api.Storage;

// Everything the API needs from the database. It is an interface so tests can use a fake.
public interface IReportStore
{
    Task<List<Suburb>> LoadSuburbsAsync();

    /// <summary>Reports at or after <paramref name="since"/>, oldest first.</summary>
    Task<List<Report>> LoadReportsAsync(DateTimeOffset since);

    Task AddAsync(Report report);
}
