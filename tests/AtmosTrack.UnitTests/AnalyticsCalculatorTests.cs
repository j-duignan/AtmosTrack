using AtmosTrack.Core.Analytics;
using AtmosTrack.Core.Dtos;

namespace AtmosTrack.UnitTests;

public class AnalyticsCalculatorTests
{
    private static readonly DateOnly Start = new(2026, 1, 1);

    private static HistoricalDailyDto D(int offset, double? max = null, double? min = null, double? mean = null, double? rain = null) =>
        new(Start.AddDays(offset), max, min, mean, rain, null);

    [Fact]
    public void Temperature_SummarisesMeanExtremesAndMonths()
    {
        var days = new List<HistoricalDailyDto>
        {
            D(0, 10, 0, 5),
            D(1, 20, 10, 15),
            D(31, 30, 20, 25) // 1 Feb
        };

        var r = AnalyticsCalculator.Temperature(days, Start, Start.AddDays(31));

        Assert.Equal(3, r.DaysWithData);
        Assert.Equal(15, r.MeanC);
        Assert.Equal(20, r.MeanMaxC);
        Assert.Equal(10, r.MeanMinC);
        Assert.Equal(new DatedValue(Start.AddDays(31), 30), r.Warmest);
        Assert.Equal(new DatedValue(Start, 0), r.Coldest);
        Assert.Equal(["2026-01", "2026-02"], r.Monthly.Select(m => m.Month));
        Assert.Equal(10, r.Monthly[0].MeanC);
        Assert.Equal(25, r.Monthly[1].MeanC);
    }

    [Fact]
    public void Temperature_IgnoresDaysWithMissingValues()
    {
        var days = new List<HistoricalDailyDto> { D(0, 10, 0, 5), D(1), D(2, mean: 15) };
        var r = AnalyticsCalculator.Temperature(days, Start, Start.AddDays(2));

        Assert.Equal(2, r.DaysWithData);
        Assert.Equal(10, r.MeanC);
        Assert.Equal(10, r.MeanMaxC);
    }

    [Fact]
    public void Temperature_NoData_ReturnsNullsNotExceptions()
    {
        var r = AnalyticsCalculator.Temperature([D(0), D(1)], Start, Start.AddDays(1));

        Assert.Equal(0, r.DaysWithData);
        Assert.Null(r.MeanC);
        Assert.Null(r.Warmest);
        Assert.Null(r.TrendCPer30Days);
        Assert.Empty(r.Monthly);
    }

    [Fact]
    public void Temperature_Trend_IsLeastSquaresSlopePer30Days()
    {
        // Mean rises exactly 0.1 °C per day -> 3 °C per 30 days.
        var days = Enumerable.Range(0, 20).Select(i => D(i, mean: 10 + 0.1 * i)).ToList();
        Assert.Equal(3.0, AnalyticsCalculator.Temperature(days, Start, Start.AddDays(19)).TrendCPer30Days);
    }

    [Fact]
    public void Temperature_Trend_NeedsEnoughDays()
    {
        var days = Enumerable.Range(0, 13).Select(i => D(i, mean: i)).ToList();
        Assert.Null(AnalyticsCalculator.Temperature(days, Start, Start.AddDays(12)).TrendCPer30Days);
    }

    [Fact]
    public void Temperature_FlatSeries_HasZeroTrend()
    {
        var days = Enumerable.Range(0, 20).Select(i => D(i, mean: 12)).ToList();
        Assert.Equal(0, AnalyticsCalculator.Temperature(days, Start, Start.AddDays(19)).TrendCPer30Days);
    }

    [Fact]
    public void Rainfall_TotalsRainyDaysAndWettest()
    {
        var days = new List<HistoricalDailyDto> { D(0, rain: 0), D(1, rain: 0.9), D(2, rain: 5), D(3, rain: 12.5), D(4, rain: 1) };
        var r = AnalyticsCalculator.Rainfall(days, Start, Start.AddDays(4));

        Assert.Equal(5, r.DaysWithData);
        Assert.Equal(19.4, r.TotalMm);
        Assert.Equal(3.9, r.MeanDailyMm);
        Assert.Equal(3, r.RainyDays); // 5, 12.5 and exactly 1.0 mm
        Assert.Equal(new DatedValue(Start.AddDays(3), 12.5), r.Wettest);
    }

    [Fact]
    public void Rainfall_LongestDrySpell_CountsConsecutiveDryDays()
    {
        var days = new List<HistoricalDailyDto>
        {
            D(0, rain: 0), D(1, rain: 0), D(2, rain: 3), D(3, rain: 0), D(4, rain: 0.5), D(5, rain: 0), D(6, rain: 0.2), D(7, rain: 2)
        };
        Assert.Equal(4, AnalyticsCalculator.Rainfall(days, Start, Start.AddDays(7)).LongestDrySpellDays); // days 3-6
    }

    [Fact]
    public void Rainfall_DataGap_BreaksADrySpell()
    {
        var days = new List<HistoricalDailyDto> { D(0, rain: 0), D(1, rain: 0), D(3, rain: 0), D(4, rain: 0) };
        Assert.Equal(2, AnalyticsCalculator.Rainfall(days, Start, Start.AddDays(4)).LongestDrySpellDays);
    }

    [Fact]
    public void Rainfall_AllDry_HasNoWettestDay()
    {
        var r = AnalyticsCalculator.Rainfall([D(0, rain: 0), D(1, rain: 0)], Start, Start.AddDays(1));
        Assert.Null(r.Wettest);
        Assert.Equal(2, r.LongestDrySpellDays);
        Assert.Equal(0, r.TotalMm);
    }

    [Fact]
    public void Rainfall_Monthly_GroupsByMonth()
    {
        var days = new List<HistoricalDailyDto> { D(0, rain: 2), D(1, rain: 3), D(31, rain: 10) };
        var r = AnalyticsCalculator.Rainfall(days, Start, Start.AddDays(31));

        Assert.Equal(5, r.Monthly[0].TotalMm);
        Assert.Equal(2, r.Monthly[0].RainyDays);
        Assert.Equal("2026-02", r.Monthly[1].Month);
        Assert.Equal(10, r.Monthly[1].TotalMm);
    }
}
