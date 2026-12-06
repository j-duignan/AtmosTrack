using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using AtmosTrack.Core.Common;
using AtmosTrack.Core.Dtos;
using AtmosTrack.Core.Interfaces;
using AtmosTrack.Core.Weather;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AtmosTrack.Infrastructure.OpenMeteo;

public sealed class OpenMeteoWeatherService(
    HttpClient http,
    IOptions<OpenMeteoOptions> options,
    TimeProvider clock,
    ILogger<OpenMeteoWeatherService> logger) : IWeatherService
{
    private const string CurrentFields =
        "temperature_2m,relative_humidity_2m,apparent_temperature,is_day,precipitation,weather_code,cloud_cover,pressure_msl,wind_speed_10m,wind_direction_10m,wind_gusts_10m";
    private const string HourlyFields =
        "temperature_2m,relative_humidity_2m,precipitation_probability,precipitation,weather_code,pressure_msl,wind_speed_10m";
    private const string DailyFields =
        "weather_code,temperature_2m_max,temperature_2m_min,precipitation_sum,precipitation_probability_max,wind_speed_10m_max,uv_index_max,sunrise,sunset";

    public async Task<Result<CurrentWeatherDto>> GetCurrentAsync(double latitude, double longitude, CancellationToken cancellationToken = default)
    {
        var url = $"v1/forecast?{Coordinates(latitude, longitude)}&current={CurrentFields}&timezone=auto&timeformat=unixtime";
        var fetched = await FetchAsync(url, cancellationToken);
        if (!fetched.IsSuccess) return Result<CurrentWeatherDto>.Fail(fetched.Error!.Kind, fetched.Error.Message);

        var data = fetched.Value!;
        if (data.Current?.Temperature is not { } temperature)
            return Result<CurrentWeatherDto>.Fail(ErrorKind.ExternalUnavailable, "The weather provider returned no current conditions.");

        var c = data.Current;
        var isDay = c.IsDay != 0;
        var code = c.WeatherCode ?? -1;
        var (description, icon) = WeatherCodeMapper.Describe(code, isDay);
        return Result<CurrentWeatherDto>.Ok(new CurrentWeatherDto(
            data.Latitude, data.Longitude, data.Timezone ?? "UTC", data.UtcOffsetSeconds,
            DateTimeOffset.FromUnixTimeSeconds(c.Time),
            temperature, c.ApparentTemperature, RoundInt(c.Humidity), c.Pressure, c.WindSpeed,
            RoundInt(c.WindDirection), c.WindGusts, c.Precipitation, RoundInt(c.CloudCover),
            isDay, code, description, icon));
    }

    public async Task<Result<ForecastDto>> GetForecastAsync(double latitude, double longitude, CancellationToken cancellationToken = default)
    {
        var o = options.Value;
        var url = $"v1/forecast?{Coordinates(latitude, longitude)}&hourly={HourlyFields}&daily={DailyFields}" +
                  $"&forecast_hours={o.HourlyForecastHours}&forecast_days={o.DailyForecastDays}&timezone=auto&timeformat=unixtime";
        var fetched = await FetchAsync(url, cancellationToken);
        if (!fetched.IsSuccess) return Result<ForecastDto>.Fail(fetched.Error!.Kind, fetched.Error.Message);

        var data = fetched.Value!;
        if (data.Hourly is null || data.Daily is null)
            return Result<ForecastDto>.Fail(ErrorKind.ExternalUnavailable, "The weather provider returned no forecast data.");

        return Result<ForecastDto>.Ok(new ForecastDto(
            data.Latitude, data.Longitude, data.Timezone ?? "UTC", data.UtcOffsetSeconds,
            clock.GetUtcNow(), MapHourly(data.Hourly), MapDaily(data.Daily, data.UtcOffsetSeconds)));
    }

    private async Task<Result<ForecastResponse>> FetchAsync(string url, CancellationToken cancellationToken)
    {
        try
        {
            var data = await http.GetFromJsonAsync<ForecastResponse>(url, cancellationToken);
            return data is null
                ? Result<ForecastResponse>.Fail(ErrorKind.ExternalUnavailable, "The weather provider returned an empty response.")
                : Result<ForecastResponse>.Ok(data);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            if (cancellationToken.IsCancellationRequested) throw;
            logger.LogWarning(ex, "Open-Meteo weather request failed: {Url}", url);
            return Result<ForecastResponse>.Fail(ErrorKind.ExternalUnavailable, "The weather service is currently unavailable.");
        }
    }

    private static IReadOnlyList<HourlyForecastPointDto> MapHourly(HourlyBlock h)
    {
        var points = new List<HourlyForecastPointDto>(h.Time.Count);
        for (var i = 0; i < h.Time.Count; i++)
        {
            var code = At(h.WeatherCode, i) ?? -1;
            var (description, icon) = WeatherCodeMapper.Describe(code);
            points.Add(new HourlyForecastPointDto(
                DateTimeOffset.FromUnixTimeSeconds(h.Time[i]),
                At(h.Temperature, i), RoundInt(At(h.Humidity, i)), RoundInt(At(h.PrecipitationProbability, i)),
                At(h.Precipitation, i), At(h.WindSpeed, i), At(h.Pressure, i), code, description, icon));
        }
        return points;
    }

    private static IReadOnlyList<DailyForecastPointDto> MapDaily(DailyBlock d, int utcOffsetSeconds)
    {
        var points = new List<DailyForecastPointDto>(d.Time.Count);
        for (var i = 0; i < d.Time.Count; i++)
        {
            var code = At(d.WeatherCode, i) ?? -1;
            var (description, icon) = WeatherCodeMapper.Describe(code);
            // Daily timestamps are local midnight as epoch seconds; shift by the offset to get the local calendar date.
            var date = DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeSeconds(d.Time[i] + utcOffsetSeconds).UtcDateTime);
            points.Add(new DailyForecastPointDto(
                date, At(d.TemperatureMax, i), At(d.TemperatureMin, i), At(d.PrecipitationSum, i),
                RoundInt(At(d.PrecipitationProbabilityMax, i)), At(d.WindSpeedMax, i), At(d.UvIndexMax, i),
                ToTime(At(d.Sunrise, i)), ToTime(At(d.Sunset, i)), code, description, icon));
        }
        return points;
    }

    private static string Coordinates(double lat, double lon) =>
        string.Create(CultureInfo.InvariantCulture, $"latitude={lat:0.####}&longitude={lon:0.####}");

    private static T? At<T>(List<T?>? list, int i) where T : struct => list is not null && i < list.Count ? list[i] : null;
    private static int? RoundInt(double? v) => v is null ? null : (int)Math.Round(v.Value);
    private static DateTimeOffset? ToTime(long? unix) => unix is null ? null : DateTimeOffset.FromUnixTimeSeconds(unix.Value);
}
