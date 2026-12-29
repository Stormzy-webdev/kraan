using Kraan.Api.Data;

namespace Kraan.Api.Tests;

public class OutageHistoryTests
{
    private const string Dry = ReportStatus.NoWater, Low = ReportStatus.LowPressure, Back = ReportStatus.Restored;
    private static readonly DateTimeOffset Now = new(2026, 6, 15, 12, 0, 0, TimeSpan.Zero);
    private static TimeSpan Hours(double h) => TimeSpan.FromHours(h);
    private static TimeSpan Days(double d) => TimeSpan.FromDays(d);

    private static Report At(DateTimeOffset at, string status = Dry) =>
        new() { Id = Guid.NewGuid(), SuburbId = "melville", Status = status, At = at, DeviceHash = "" };

    // A report this long before Now.
    private static Report Ago(double hours, string status = Dry) => At(Now - Hours(hours), status);

    private static YearHistory History(params Report[] reports) => OutageHistory.ForYear(reports, Now);

    [Fact]
    public void No_reports_means_no_outages()
    {
        var history = History();
        Assert.Equal((2026, 0, TimeSpan.Zero), (history.Year, history.OutageCount, history.Total));
    }

    [Fact]
    public void Running_outage_counts_to_now()
    {
        var outage = Assert.Single(History(Ago(5), Ago(2)).Outages);
        Assert.Equal(Now - Hours(5), outage.StartedAt);
        Assert.Null(outage.EndedAt);
        Assert.Null(outage.EndedBy);
        Assert.Equal(Hours(5), outage.Duration);
        Assert.Equal(2, outage.ReportCount);
    }

    [Fact]
    public void Restored_ends_it_and_is_not_counted_as_a_report()
    {
        var outage = Assert.Single(History(Ago(10), Ago(9), Ago(4, Back)).Outages);
        Assert.Equal((Now - Hours(4), "restored", Hours(6), 2),
            (outage.EndedAt, outage.EndedBy, outage.Duration, outage.ReportCount));
    }

    [Fact]
    public void Several_restored_in_a_row_keep_the_first_as_the_end()
    {
        var history = History(Ago(10), Ago(8, Back), Ago(7, Back), Ago(6, Back));
        Assert.Equal(Hours(2), Assert.Single(history.Outages).Duration);
    }

    [Fact]
    public void Restored_with_no_outage_is_ignored() => Assert.Empty(History(Ago(3, Back)).Outages);

    [Fact]
    public void Low_pressure_alone_is_not_an_outage() =>
        Assert.Empty(History(Ago(30, Low), Ago(20, Low), Ago(10, Back), Ago(1, Low)).Outages);

    [Theory]
    [InlineData(Low, Dry, Low)]
    [InlineData(Dry, Low, Low)]
    [InlineData(Low, Low, Dry)]
    public void One_no_water_makes_the_whole_streak_count(string first, string second, string third)
    {
        var outage = Assert.Single(History(Ago(9, first), Ago(6, second), Ago(3, third)).Outages);
        Assert.Equal((Hours(9), 3), (outage.Duration, outage.ReportCount));
    }

    [Fact]
    public void Exactly_three_days_of_silence_is_still_running()
    {
        var outage = Assert.Single(History(At(Now - Days(3))).Outages);
        Assert.Null(outage.EndedAt);
        Assert.Equal(Days(3), outage.Duration);
    }

    [Fact]
    public void Just_over_three_days_of_silence_ended_it_at_the_last_report()
    {
        var last = Now - Days(3) - TimeSpan.FromMilliseconds(1);
        var outage = Assert.Single(History(At(last - Hours(5)), At(last)).Outages);
        Assert.Equal((last, "no_reports", Hours(5)), (outage.EndedAt, outage.EndedBy, outage.Duration));
    }

    [Fact]
    public void Reports_exactly_three_days_apart_are_one_outage()
    {
        var outage = Assert.Single(History(At(Now - Days(4)), At(Now - Days(1))).Outages);
        Assert.Equal(Days(4), outage.Duration);
    }

    [Fact]
    public void A_gap_then_a_new_report_starts_a_new_outage_newest_first()
    {
        var history = History(At(Now - Days(10)), At(Now - Days(9)), At(Now - Days(1)));
        Assert.Equal(2, history.OutageCount);
        Assert.Null(history.Outages[0].EndedAt);
        Assert.Equal("no_reports", history.Outages[1].EndedBy);
        Assert.Equal(Days(1) + Days(1), history.Total);
    }

    [Fact]
    public void A_gap_then_restored_does_not_stretch_the_outage()
    {
        var outage = Assert.Single(History(At(Now - Days(10)), At(Now - Days(9)), At(Now - Days(2), Back)).Outages);
        Assert.Equal((Now - Days(9), "no_reports", Days(1)), (outage.EndedAt, outage.EndedBy, outage.Duration));
    }

    // Midnight on 1 January in South Africa is 22:00 UTC on 31 December.
    private static readonly DateTimeOffset NewYear = new(2025, 12, 31, 22, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Outage_across_new_year_only_adds_this_years_part_to_the_total()
    {
        var history = History(At(NewYear - Hours(3)), At(NewYear + Hours(5), Back));
        Assert.Equal(1, history.OutageCount);
        Assert.Equal(Hours(5), history.Total);
        Assert.Equal(Hours(8), history.Outages[0].Duration);
    }

    [Fact]
    public void Outage_that_ended_before_south_african_new_year_is_left_out()
    {
        // 21:00 UTC on 31 December is still 2025 in South Africa.
        Assert.Empty(History(At(NewYear - Hours(3)), At(NewYear - Hours(1), Back)).Outages);
    }

    [Fact]
    public void Outage_just_after_south_african_new_year_counts_although_utc_says_last_year()
    {
        var history = History(At(NewYear + Hours(0.5)), At(NewYear + Hours(1.5), Back));
        Assert.Equal((1, Hours(1)), (history.OutageCount, history.Total));
    }

    [Fact]
    public void Year_comes_from_south_african_time()
    {
        var history = OutageHistory.ForYear([], NewYear);
        Assert.Equal(2026, history.Year);
    }

    [Fact]
    public void Running_returns_only_the_current_streak()
    {
        Report[] reports = [At(Now - Days(20)), At(Now - Days(19), Back), Ago(2, Low), Ago(1)];
        Assert.Equal(reports[2..], OutageHistory.OnTheMap(reports, Now));
        Assert.Single(OutageHistory.OnTheMap([At(Now - Days(3)), At(Now - Days(1), Back)], Now)); // back on today
        Assert.Empty(OutageHistory.OnTheMap([At(Now - Days(3)), At(Now - Days(1.1), Back)], Now));
        Assert.Empty(OutageHistory.OnTheMap([At(Now - Days(4))], Now));
    }

    [Fact]
    public void Back_on_stays_on_the_map_for_a_day_after_the_latest_restored()
    {
        Report[] reports = [Ago(50), Ago(30, Back), Ago(1, Back)];
        Assert.Equal(reports[..1], OutageHistory.OnTheMap(reports, Now));
    }
}
