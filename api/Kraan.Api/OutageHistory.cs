using Kraan.Api.Data;

namespace Kraan.Api;

// Null EndedAt and EndedBy mean the outage is still running.
public record Outage(DateTimeOffset StartedAt, DateTimeOffset? EndedAt, TimeSpan Duration, int ReportCount, string? EndedBy);

public record YearHistory(int Year, int OutageCount, TimeSpan Total, List<Outage> Outages);

// Turns one suburb's reports into past and current outages. No database code here.
// The grouping follows src/lib/status.js.
public static class OutageHistory
{
    // More than this with no report means the outage is over.
    public static readonly TimeSpan StaleAfter = TimeSpan.FromDays(3);

    // South African time is always UTC+2 (no daylight saving), so a fixed offset is enough
    // and behaves the same on Windows and Linux.
    private static readonly TimeSpan SouthAfrica = TimeSpan.FromHours(2);

    private record Streak(List<Report> Reports, DateTimeOffset? EndedAt, string? EndedBy);

    /// <summary>Outages touching this year, newest first. Reports must be one suburb's, oldest first.</summary>
    public static YearHistory ForYear(IEnumerable<Report> reports, DateTimeOffset now)
    {
        var year = now.ToOffset(SouthAfrica).Year;
        var yearStart = new DateTimeOffset(year, 1, 1, 0, 0, 0, SouthAfrica);

        var outages = new List<Outage>();
        var total = TimeSpan.Zero;
        foreach (var streak in Streaks(reports, now))
        {
            // Low pressure on its own isn't an outage. With one "no water" the whole streak counts.
            if (!streak.Reports.Any(r => r.Status == ReportStatus.NoWater)) continue;

            var start = streak.Reports[0].At;
            var end = streak.EndedAt ?? now; // a running outage counts up to now
            if (end <= yearStart && start < yearStart) continue; // entirely before this year

            // The total only counts the part inside this year; Duration is the whole outage.
            total += end - (start > yearStart ? start : yearStart);
            outages.Add(new Outage(start, streak.EndedAt, end - start, streak.Reports.Count, streak.EndedBy));
        }

        outages.Reverse();
        return new YearHistory(year, outages.Count, total, outages);
    }

    /// <summary>
    /// The reports of the streak the map is showing now: still going on, or "back on" with the
    /// latest "restored" in the last day (as in status.js). Empty if none. Same input as ForYear.
    /// </summary>
    public static List<Report> OnTheMap(IReadOnlyCollection<Report> reports, DateTimeOffset now)
    {
        var last = Streaks(reports, now).LastOrDefault();
        if (last is null) return [];
        // When a streak ended with "restored", every report after it is another "restored".
        var backOnToday = last.EndedBy == "restored" && now - reports.Last().At <= TimeSpan.FromDays(1);
        return last.EndedBy is null || backOnToday ? last.Reports : [];
    }

    // Splits reports into streaks of "no water" / "low pressure", oldest first.
    private static List<Streak> Streaks(IEnumerable<Report> reports, DateTimeOffset now)
    {
        var streaks = new List<Streak>();
        var current = new List<Report>();

        void Close(DateTimeOffset? endedAt, string? endedBy)
        {
            streaks.Add(new Streak(current, endedAt, endedBy));
            current = [];
        }

        foreach (var report in reports)
        {
            // Too long a silence: the streak ended at its last report. Checked first, so a late
            // "restored" doesn't stretch it.
            if (current.Count > 0 && report.At - current[^1].At > StaleAfter)
                Close(current[^1].At, "no_reports");

            if (report.Status != ReportStatus.Restored) current.Add(report);
            else if (current.Count > 0) Close(report.At, "restored");
            // else: another "restored" with nothing to end
        }

        if (current.Count > 0)
        {
            if (now - current[^1].At > StaleAfter) Close(current[^1].At, "no_reports");
            else Close(null, null);
        }
        return streaks;
    }
}
