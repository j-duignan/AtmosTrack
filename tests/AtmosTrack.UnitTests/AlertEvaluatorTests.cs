using AtmosTrack.Core.Alerts;
using AtmosTrack.Core.Dtos;
using AtmosTrack.Core.Entities;

namespace AtmosTrack.UnitTests;

public class AlertEvaluatorTests
{
    private static readonly DateOnly Day = new(2026, 12, 7);

    private static DailyForecastPointDto DayPoint(double? max = 15, double? min = 5, double? rain = 0, double? wind = 10, int code = 3) =>
        new(Day, max, min, rain, 0, wind, 1, null, null, code, "", "");

    private static ForecastDto Forecast(DailyForecastPointDto[]? daily = null, HourlyForecastPointDto[]? hourly = null, int offsetSeconds = 0) =>
        new(0, 0, "UTC", offsetSeconds, DateTimeOffset.UtcNow, hourly ?? [], daily ?? []);

    private static HourlyForecastPointDto Hour(DateTimeOffset t, int code) => new(t, 15, 50, 10, 0, 5, 1010, code, "", "");

    [Fact]
    public void MildWeather_RaisesNoAlerts() =>
        Assert.Empty(AlertEvaluator.Evaluate(Forecast([DayPoint()])));

    [Theory]
    [InlineData(29.9, null)]
    [InlineData(30, AlertSeverity.Advisory)]
    [InlineData(35, AlertSeverity.Warning)]
    [InlineData(41, AlertSeverity.Severe)]
    public void HighTemperature_IsGradedByThreshold(double max, AlertSeverity? expected)
    {
        var alerts = AlertEvaluator.Evaluate(Forecast([DayPoint(max: max)]));
        Assert.Equal(expected, alerts.SingleOrDefault(a => a.Type == AlertType.HighTemperature)?.Severity);
    }

    [Theory]
    [InlineData(-4.9, null)]
    [InlineData(-5, AlertSeverity.Advisory)]
    [InlineData(-15, AlertSeverity.Warning)]
    [InlineData(-30, AlertSeverity.Severe)]
    public void LowTemperature_IsGradedByThreshold(double min, AlertSeverity? expected)
    {
        var alerts = AlertEvaluator.Evaluate(Forecast([DayPoint(min: min)]));
        Assert.Equal(expected, alerts.SingleOrDefault(a => a.Type == AlertType.LowTemperature)?.Severity);
    }

    [Theory]
    [InlineData(24, null)]
    [InlineData(25, AlertSeverity.Advisory)]
    [InlineData(60, AlertSeverity.Warning)]
    [InlineData(120, AlertSeverity.Severe)]
    public void HeavyRain_IsGradedByThreshold(double rain, AlertSeverity? expected)
    {
        var alerts = AlertEvaluator.Evaluate(Forecast([DayPoint(rain: rain)]));
        Assert.Equal(expected, alerts.SingleOrDefault(a => a.Type == AlertType.HeavyRain)?.Severity);
    }

    [Theory]
    [InlineData(49, null)]
    [InlineData(50, AlertSeverity.Advisory)]
    [InlineData(80, AlertSeverity.Warning)]
    [InlineData(105, AlertSeverity.Severe)]
    public void StrongWind_IsGradedByThreshold(double wind, AlertSeverity? expected)
    {
        var alerts = AlertEvaluator.Evaluate(Forecast([DayPoint(wind: wind)]));
        Assert.Equal(expected, alerts.SingleOrDefault(a => a.Type == AlertType.StrongWind)?.Severity);
    }

    [Fact]
    public void MissingValues_AreIgnored() =>
        Assert.Empty(AlertEvaluator.Evaluate(Forecast([DayPoint(max: null, min: null, rain: null, wind: null)])));

    [Fact]
    public void HeavySnowCode_RaisesAdvisory()
    {
        var alert = Assert.Single(AlertEvaluator.Evaluate(Forecast([DayPoint(code: 75)])));
        Assert.Equal((AlertType.HeavySnow, AlertSeverity.Advisory), (alert.Type, alert.Severity));
    }

    [Fact]
    public void Alert_SpansTheLocalDay_ExpressedInUtc()
    {
        // UTC+10: local midnight on 7 Dec is 14:00 UTC on 6 Dec.
        var alert = Assert.Single(AlertEvaluator.Evaluate(Forecast([DayPoint(max: 36)], offsetSeconds: 10 * 3600)));

        Assert.Equal(new DateTime(2026, 12, 6, 14, 0, 0, DateTimeKind.Utc), alert.StartsUtc);
        Assert.Equal(alert.StartsUtc.AddDays(1), alert.ExpiresUtc);
        Assert.Equal(DateTimeKind.Utc, alert.StartsUtc.Kind);
    }

    [Fact]
    public void Thunderstorm_OneAlertPerLocalDay_GradedByWorstHour()
    {
        var t = new DateTimeOffset(2026, 12, 7, 14, 0, 0, TimeSpan.Zero);
        var forecast = Forecast(hourly: [Hour(t, 95), Hour(t.AddHours(1), 96), Hour(t.AddHours(2), 3), Hour(t.AddHours(3), 95)]);

        var alert = Assert.Single(AlertEvaluator.Evaluate(forecast));

        Assert.Equal((AlertType.Thunderstorm, AlertSeverity.Warning), (alert.Type, alert.Severity));
        Assert.Equal(new DateTime(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc), alert.StartsUtc);
        Assert.Contains("14:00", alert.Message);
        Assert.Contains("18:00", alert.Message);
    }

    [Fact]
    public void Thunderstorm_PlainCode95_IsAdvisory()
    {
        var forecast = Forecast(hourly: [Hour(new DateTimeOffset(2026, 12, 7, 14, 0, 0, TimeSpan.Zero), 95)]);
        Assert.Equal(AlertSeverity.Advisory, Assert.Single(AlertEvaluator.Evaluate(forecast)).Severity);
    }

    [Fact]
    public void Evaluate_IsDeterministic()
    {
        var f = Forecast([DayPoint(max: 38, rain: 55, wind: 90)]);
        Assert.Equal(AlertEvaluator.Evaluate(f).Select(a => (a.Type, a.Severity, a.StartsUtc)),
                     AlertEvaluator.Evaluate(f).Select(a => (a.Type, a.Severity, a.StartsUtc)));
    }
}
