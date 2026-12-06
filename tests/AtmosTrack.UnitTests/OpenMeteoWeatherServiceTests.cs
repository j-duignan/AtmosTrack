using AtmosTrack.Core.Common;
using AtmosTrack.Infrastructure.OpenMeteo;
using AtmosTrack.UnitTests.Fixtures;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AtmosTrack.UnitTests;

public class OpenMeteoWeatherServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 13, 0, 0, TimeSpan.Zero);

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static OpenMeteoWeatherService Create(StubHttpHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://wx.test/") },
            Options.Create(new OpenMeteoOptions()), new FixedClock(Now), NullLogger<OpenMeteoWeatherService>.Instance);

    // 1796562000 = 2026-12-06T13:00:00Z
    private const string CurrentJson = """
        {"latitude":51.5,"longitude":-0.12,"timezone":"Europe/London","utc_offset_seconds":0,
         "current":{"time":1796562000,"temperature_2m":9.9,"apparent_temperature":7.9,"relative_humidity_2m":76,
                    "pressure_msl":1040.9,"wind_speed_10m":6.8,"wind_direction_10m":86,"wind_gusts_10m":15.5,
                    "precipitation":0.0,"cloud_cover":91,"is_day":0,"weather_code":3}}
        """;

    [Fact]
    public async Task GetCurrent_MapsFields()
    {
        var handler = StubHttpHandler.Json(CurrentJson);
        var result = await Create(handler).GetCurrentAsync(51.5, -0.12);

        Assert.True(result.IsSuccess);
        var w = result.Value!;
        Assert.Equal(9.9, w.TemperatureC);
        Assert.Equal(76, w.HumidityPercent);
        Assert.Equal(1040.9, w.PressureHpa);
        Assert.Equal(86, w.WindDirectionDegrees);
        Assert.False(w.IsDay);
        Assert.Equal("Overcast", w.Description);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1796562000), w.ObservedAtUtc);
        Assert.Contains("latitude=51.5&longitude=-0.12", handler.Requests.Single().Query);
    }

    [Fact]
    public async Task GetCurrent_MissingCurrentBlock_IsExternalUnavailable()
    {
        var result = await Create(StubHttpHandler.Json("""{"latitude":1,"longitude":1}""")).GetCurrentAsync(1, 1);
        Assert.Equal(ErrorKind.ExternalUnavailable, result.Error!.Kind);
    }

    [Fact]
    public async Task GetForecast_MapsHourlyAndDaily_AndStampsIssueTime()
    {
        // UTC+2 location; daily timestamps are local midnight (2026-12-06T00:00+02:00 = 2026-12-05T22:00Z).
        var dailyMidnight = new DateTimeOffset(2026, 12, 5, 22, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds();
        var json = $$$"""
            {"latitude":48.0,"longitude":11.0,"timezone":"Europe/Berlin","utc_offset_seconds":7200,
             "hourly":{"time":[1796562000,1796565600],"temperature_2m":[5.0,null],"weather_code":[61,null],
                       "precipitation_probability":[40.0,50.0]},
             "daily":{"time":[{{{dailyMidnight}}}],"temperature_2m_max":[7.5],"temperature_2m_min":[2.0],
                      "weather_code":[63],"sunrise":[1796540000],"sunset":[1796570000]}}
            """;

        var result = await Create(StubHttpHandler.Json(json)).GetForecastAsync(48, 11);

        Assert.True(result.IsSuccess);
        var f = result.Value!;
        Assert.Equal(Now, f.IssuedAtUtc);
        Assert.Equal(2, f.Hourly.Count);
        Assert.Equal(5.0, f.Hourly[0].TemperatureC);
        Assert.Null(f.Hourly[1].TemperatureC);
        Assert.Equal("Slight rain", f.Hourly[0].Description);
        Assert.Equal(40, f.Hourly[0].PrecipitationProbabilityPercent);
        var day = Assert.Single(f.Daily);
        Assert.Equal(new DateOnly(2026, 12, 6), day.Date);
        Assert.Equal(7.5, day.TemperatureMaxC);
        Assert.Null(day.WindSpeedMaxKmh);
        Assert.Equal("Moderate rain", day.Description);
    }

    [Fact]
    public async Task GetForecast_RequestsConfiguredHorizon()
    {
        var handler = StubHttpHandler.Json("""{"hourly":{"time":[]},"daily":{"time":[]}}""");
        await Create(handler).GetForecastAsync(0, 0);
        var query = handler.Requests.Single().Query;
        Assert.Contains("forecast_hours=48", query);
        Assert.Contains("forecast_days=7", query);
        Assert.Contains("timeformat=unixtime", query);
    }

    [Fact]
    public async Task GetForecast_ServerError_IsExternalUnavailable()
    {
        var result = await Create(StubHttpHandler.Json("{}", System.Net.HttpStatusCode.BadGateway)).GetForecastAsync(0, 0);
        Assert.Equal(ErrorKind.ExternalUnavailable, result.Error!.Kind);
    }

    [Fact]
    public async Task GetCurrent_CallerCancellation_Propagates()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var service = Create(StubHttpHandler.Throwing(new TaskCanceledException()));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.GetCurrentAsync(0, 0, cts.Token));
    }
}
