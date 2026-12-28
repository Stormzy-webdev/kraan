using System.Collections.Immutable;
using Kraan.Api.Data;

namespace Kraan.Api.Storage;

// What readers see. It is never changed: a new report makes a new Snapshot.
// Reports are kept oldest first.
public record Snapshot(IReadOnlyList<Suburb> Suburbs, ImmutableList<Report> Reports);

// Either Report is set (accepted) or Wait says how long the device must still wait.
public record AddResult(Report? Report, TimeSpan Wait);

// Keeps suburbs and recent reports in memory, so reading never touches (or wakes) the database.
//
// IMPORTANT: this only works while ONE copy of the API is running, which is all the free
// App Service plan (F1) allows. A second copy would not see the first one's new reports,
// and each would apply the 30 minute limit on its own.
public class ReportCache(IReportStore store, TimeProvider clock)
{
    public static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(30);

    // A bit more than a year, so "this year" history is always complete.
    private static readonly TimeSpan Keep = TimeSpan.FromDays(400);

    private readonly SemaphoreSlim _loadLock = new(1, 1);
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private volatile Snapshot? _snapshot;
    private volatile Exception? _loadError;
    private volatile int _failedLoads;
    private bool _reloadBeforeNextWrite; // only touched while holding _writeLock

    /// <summary>The current data. Loads it from the database the first time.</summary>
    public async Task<Snapshot> GetAsync()
    {
        if (_snapshot is { } ready) return ready;

        var failedBefore = _failedLoads;
        await _loadLock.WaitAsync();
        try
        {
            if (_snapshot is { } loaded) return loaded; // someone else loaded it while we waited

            // The load we were waiting for failed: fail too. Otherwise every queued request would
            // spend another minute retrying, one after the other. The next new request tries again.
            if (_failedLoads != failedBefore)
                throw new InvalidOperationException("Loading from the database failed.", _loadError);

            try
            {
                return _snapshot = await LoadAsync();
            }
            catch (Exception error)
            {
                _loadError = error;
                _failedLoads++;
                throw;
            }
        }
        finally
        {
            _loadLock.Release();
        }
    }

    /// <summary>
    /// Saves a new report unless this device reported this suburb in the last 30 minutes.
    /// The caller must have checked that the suburb and status exist.
    /// </summary>
    public async Task<AddResult> AddAsync(string suburbId, string status, string deviceHash)
    {
        await GetAsync();

        // One writer at a time, so two taps at the same moment can't both pass the limit.
        await _writeLock.WaitAsync();
        try
        {
            if (_reloadBeforeNextWrite)
            {
                _snapshot = await LoadAsync();
                _reloadBeforeNextWrite = false;
            }
            var snapshot = _snapshot!;

            // Server time, in whole milliseconds because that is what the frontend gets.
            // Never earlier than the newest report, so times only go up even if the clock jumps back.
            var at = DateTimeOffset.FromUnixTimeMilliseconds(clock.GetUtcNow().ToUnixTimeMilliseconds());
            if (snapshot.Reports.Count > 0 && snapshot.Reports[^1].At > at) at = snapshot.Reports[^1].At;

            var mine = snapshot.Reports.FindLast(r => r.SuburbId == suburbId && r.DeviceHash == deviceHash);
            if (mine is not null && at - mine.At < Cooldown)
                return new AddResult(null, mine.At + Cooldown - at);

            var report = new Report
            {
                Id = Guid.NewGuid(),
                SuburbId = suburbId,
                Status = status,
                At = at,
                DeviceHash = deviceHash,
            };

            // Database first, memory second: if saving fails, nobody sees a report that isn't stored.
            // No cancellation token on purpose, so a caller hanging up can't stop us halfway.
            try
            {
                await store.AddAsync(report);
            }
            catch
            {
                // A dropped connection can fail AFTER the row was saved. Re-read before the next write.
                _reloadBeforeNextWrite = true;
                throw;
            }

            _snapshot = snapshot with { Reports = snapshot.Reports.Add(report) };
            return new AddResult(report, TimeSpan.Zero);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    private async Task<Snapshot> LoadAsync()
    {
        var suburbs = await store.LoadSuburbsAsync();
        var reports = await store.LoadReportsAsync(clock.GetUtcNow() - Keep);
        return new Snapshot(suburbs, reports.ToImmutableList());
    }
}
