using System.Globalization;
using AtmosTrack.Core.Dtos;

namespace AtmosTrack.Core.Analytics;

/// <summary>Pure statistics over daily historical data. Days with missing values are ignored per metric.</summary>
public static class AnalyticsCalculator
{
    private const double RainyDayThresholdMm = 1.0;
    private const int MinDaysForTrend = 14;

    public static TemperatureAnalyticsDto Temperature(IReadOnlyList<HistoricalDailyDto> days, DateOnly from, DateOnly to)
    {
        var withMean = days.Where(d => d.TemperatureMeanC.HasValue).OrderBy(d => d.Date).ToList();
        var maxes = days.Where(d => d.TemperatureMaxC.HasValue).ToList();
        var mins = days.Where(d => d.TemperatureMinC.HasValue).ToList();

        DatedValue? warmest = null, coldest = null;
        if (maxes.Count > 0) { var m = maxes.MaxBy(d => d.TemperatureMaxC)!; warmest = new(m.Date, m.TemperatureMaxC!.Value); }
        if (mins.Count > 0) { var m = mins.MinBy(d => d.TemperatureMinC)!; coldest = new(m.Date, m.TemperatureMinC!.Value); }

        var monthly = withMean.GroupBy(d => Month(d.Date))
            .Select(g => new MonthlyTemperatureDto(
                g.Key, g.Count(), Round(g.Average(d => d.TemperatureMeanC!.Value)),
                Round(AverageOrNaN(g.Select(d => d.TemperatureMaxC))),
                Round(AverageOrNaN(g.Select(d => d.TemperatureMinC)))))
            .OrderBy(m => m.Month).ToList();

        return new TemperatureAnalyticsDto(
            from, to, withMean.Count,
            withMean.Count > 0 ? Round(withMean.Average(d => d.TemperatureMeanC!.Value)) : null,
            maxes.Count > 0 ? Round(maxes.Average(d => d.TemperatureMaxC!.Value)) : null,
            mins.Count > 0 ? Round(mins.Average(d => d.TemperatureMinC!.Value)) : null,
            warmest, coldest, Trend(withMean), monthly, days.OrderBy(d => d.Date).ToList());
    }

    public static RainfallAnalyticsDto Rainfall(IReadOnlyList<HistoricalDailyDto> days, DateOnly from, DateOnly to)
    {
        var data = days.Where(d => d.PrecipitationSumMm.HasValue).OrderBy(d => d.Date).ToList();

        DatedValue? wettest = null;
        if (data.Count > 0)
        {
            var w = data.MaxBy(d => d.PrecipitationSumMm)!;
            if (w.PrecipitationSumMm > 0) wettest = new(w.Date, w.PrecipitationSumMm!.Value);
        }

        var total = data.Sum(d => d.PrecipitationSumMm!.Value);
        var monthly = data.GroupBy(d => Month(d.Date))
            .Select(g => new MonthlyRainfallDto(g.Key, g.Count(), Round(g.Sum(d => d.PrecipitationSumMm!.Value)),
                g.Count(d => d.PrecipitationSumMm >= RainyDayThresholdMm)))
            .OrderBy(m => m.Month).ToList();

        return new RainfallAnalyticsDto(
            from, to, data.Count, Round(total), data.Count > 0 ? Round(total / data.Count) : 0,
            data.Count(d => d.PrecipitationSumMm >= RainyDayThresholdMm), wettest, LongestDrySpell(data), monthly,
            data.Select(d => new DatedValue(d.Date, d.PrecipitationSumMm!.Value)).ToList());
    }

    /// <summary>Longest run of consecutive calendar days below the rainy-day threshold. A gap in the data breaks the run.</summary>
    private static int LongestDrySpell(List<HistoricalDailyDto> ordered)
    {
        int best = 0, run = 0;
        DateOnly? previous = null;
        foreach (var d in ordered)
        {
            var consecutive = previous is { } p && d.Date.DayNumber - p.DayNumber == 1;
            if (d.PrecipitationSumMm < RainyDayThresholdMm) run = consecutive ? run + 1 : 1;
            else run = 0;
            best = Math.Max(best, run);
            previous = d.Date;
        }
        return best;
    }

    private static double? Trend(List<HistoricalDailyDto> ordered)
    {
        if (ordered.Count < MinDaysForTrend) return null;
        var x0 = ordered[0].Date.DayNumber;
        var xs = ordered.Select(d => (double)(d.Date.DayNumber - x0)).ToArray();
        var ys = ordered.Select(d => d.TemperatureMeanC!.Value).ToArray();
        var xm = xs.Average();
        var ym = ys.Average();
        var denominator = xs.Sum(x => (x - xm) * (x - xm));
        if (denominator == 0) return null;
        var slopePerDay = xs.Zip(ys, (x, y) => (x - xm) * (y - ym)).Sum() / denominator;
        return Round(slopePerDay * 30);
    }

    private static double AverageOrNaN(IEnumerable<double?> values)
    {
        var list = values.Where(v => v.HasValue).Select(v => v!.Value).ToList();
        return list.Count == 0 ? double.NaN : list.Average();
    }

    private static string Month(DateOnly d) => d.ToString("yyyy-MM", CultureInfo.InvariantCulture);
    private static double Round(double v) => double.IsNaN(v) ? v : Math.Round(v, 1);
}
