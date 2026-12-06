using System.Globalization;
using AtmosTrack.Core.Dtos;
using AtmosTrack.Core.Entities;

namespace AtmosTrack.Core.Alerts;

public sealed record AlertCandidate(AlertType Type, AlertSeverity Severity, string Title, string Message, DateTime StartsUtc, DateTime ExpiresUtc);

/// <summary>Severity cut-offs: a value at or beyond each step grades Advisory, Warning, Severe.</summary>
public sealed record AlertThresholds(
    (double Advisory, double Warning, double Severe) HighTemperatureC,
    (double Advisory, double Warning, double Severe) LowTemperatureC,
    (double Advisory, double Warning, double Severe) DailyRainMm,
    (double Advisory, double Warning, double Severe) WindKmh)
{
    public static AlertThresholds Default { get; } = new(
        HighTemperatureC: (30, 35, 40),
        LowTemperatureC: (-5, -15, -25),
        DailyRainMm: (25, 50, 100),
        WindKmh: (50, 75, 100));
}

/// <summary>Derives weather alerts from a forecast. Pure function: no I/O, deterministic.</summary>
public static class AlertEvaluator
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static IReadOnlyList<AlertCandidate> Evaluate(ForecastDto forecast, AlertThresholds? thresholds = null)
    {
        var t = thresholds ?? AlertThresholds.Default;
        var offset = TimeSpan.FromSeconds(forecast.UtcOffsetSeconds);
        var alerts = new List<AlertCandidate>();

        foreach (var d in forecast.Daily)
        {
            var start = LocalMidnightUtc(d.Date, offset);
            var end = start.AddDays(1);
            var day = d.Date.ToString("ddd d MMM", Inv);

            if (d.TemperatureMaxC is { } hi && GradeAtLeast(hi, t.HighTemperatureC) is { } hiSev)
                alerts.Add(new(AlertType.HighTemperature, hiSev, $"High temperature ({hi.ToString("0", Inv)}°C)",
                    $"A daytime high of {hi.ToString("0.#", Inv)}°C is forecast on {day}.", start, end));

            if (d.TemperatureMinC is { } lo && GradeAtMost(lo, t.LowTemperatureC) is { } loSev)
                alerts.Add(new(AlertType.LowTemperature, loSev, $"Severe cold ({lo.ToString("0", Inv)}°C)",
                    $"A low of {lo.ToString("0.#", Inv)}°C is forecast on {day}.", start, end));

            if (d.PrecipitationSumMm is { } rain && GradeAtLeast(rain, t.DailyRainMm) is { } rainSev)
                alerts.Add(new(AlertType.HeavyRain, rainSev, $"Heavy rain ({rain.ToString("0", Inv)} mm)",
                    $"{rain.ToString("0.#", Inv)} mm of precipitation is forecast on {day}.", start, end));

            if (d.WindSpeedMaxKmh is { } wind && GradeAtLeast(wind, t.WindKmh) is { } windSev)
                alerts.Add(new(AlertType.StrongWind, windSev, $"Strong wind ({wind.ToString("0", Inv)} km/h)",
                    $"Winds up to {wind.ToString("0", Inv)} km/h are forecast on {day}.", start, end));

            if (d.WeatherCode is 75 or 86)
                alerts.Add(new(AlertType.HeavySnow, AlertSeverity.Advisory, "Heavy snow",
                    $"Heavy snowfall is the dominant condition forecast on {day}.", start, end));
        }

        // Thunderstorms come from the hourly series: one alert per local day, graded by the worst hour.
        foreach (var group in forecast.Hourly.Where(h => h.WeatherCode is 95 or 96 or 99)
                     .GroupBy(h => DateOnly.FromDateTime(h.TimeUtc.UtcDateTime + offset)))
        {
            var severity = group.Any(h => h.WeatherCode is 96 or 99) ? AlertSeverity.Warning : AlertSeverity.Advisory;
            var first = group.Min(h => h.TimeUtc);
            var last = group.Max(h => h.TimeUtc);
            var from = (first.UtcDateTime + offset).ToString("HH:mm", Inv);
            var to = (last.UtcDateTime.AddHours(1) + offset).ToString("HH:mm", Inv);
            var start = LocalMidnightUtc(group.Key, offset);
            alerts.Add(new(AlertType.Thunderstorm, severity,
                severity == AlertSeverity.Warning ? "Thunderstorms with hail" : "Thunderstorms",
                $"Thunderstorms are forecast on {group.Key.ToString("ddd d MMM", Inv)} between about {from} and {to} local time.",
                start, start.AddDays(1)));
        }

        return alerts;
    }

    private static DateTime LocalMidnightUtc(DateOnly date, TimeSpan offset) =>
        DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc) - offset;

    private static AlertSeverity? GradeAtLeast(double v, (double Advisory, double Warning, double Severe) t) =>
        v >= t.Severe ? AlertSeverity.Severe : v >= t.Warning ? AlertSeverity.Warning : v >= t.Advisory ? AlertSeverity.Advisory : null;

    private static AlertSeverity? GradeAtMost(double v, (double Advisory, double Warning, double Severe) t) =>
        v <= t.Severe ? AlertSeverity.Severe : v <= t.Warning ? AlertSeverity.Warning : v <= t.Advisory ? AlertSeverity.Advisory : null;
}
