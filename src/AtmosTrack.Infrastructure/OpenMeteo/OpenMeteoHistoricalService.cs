using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using AtmosTrack.Core.Common;
using AtmosTrack.Core.Dtos;
using AtmosTrack.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtmosTrack.Infrastructure.OpenMeteo;

/// <summary>Open-Meteo Historical Weather API (archive-api.open-meteo.com), daily aggregates.</summary>
public sealed class OpenMeteoHistoricalService(HttpClient http, ILogger<OpenMeteoHistoricalService> logger) : IHistoricalWeatherService
{
    private const string DailyFields = "temperature_2m_max,temperature_2m_min,temperature_2m_mean,precipitation_sum,wind_speed_10m_max";

    public async Task<Result<IReadOnlyList<HistoricalDailyDto>>> GetDailyAsync(
        double latitude, double longitude, DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        if (to < from)
            return Result<IReadOnlyList<HistoricalDailyDto>>.Fail(ErrorKind.Validation, "The end date must not be before the start date.");

        var url = string.Create(CultureInfo.InvariantCulture,
            $"v1/archive?latitude={latitude:0.####}&longitude={longitude:0.####}&start_date={from:yyyy-MM-dd}&end_date={to:yyyy-MM-dd}&daily={DailyFields}&timezone=auto");
        try
        {
            var response = await http.GetFromJsonAsync<HistoricalResponse>(url, cancellationToken);
            if (response?.Daily is not { } d)
                return Result<IReadOnlyList<HistoricalDailyDto>>.Fail(ErrorKind.ExternalUnavailable, "The historical weather service returned no data.");

            var days = new List<HistoricalDailyDto>(d.Time.Count);
            for (var i = 0; i < d.Time.Count; i++)
            {
                if (!DateOnly.TryParseExact(d.Time[i], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)) continue;
                days.Add(new HistoricalDailyDto(date, At(d.TemperatureMax, i), At(d.TemperatureMin, i), At(d.TemperatureMean, i),
                    At(d.PrecipitationSum, i), At(d.WindSpeedMax, i)));
            }
            return Result<IReadOnlyList<HistoricalDailyDto>>.Ok(days);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            if (cancellationToken.IsCancellationRequested) throw;
            logger.LogWarning(ex, "Open-Meteo historical request failed: {Url}", url);
            return Result<IReadOnlyList<HistoricalDailyDto>>.Fail(ErrorKind.ExternalUnavailable, "The historical weather service is currently unavailable.");
        }
    }

    private static double? At(List<double?>? list, int i) => list is not null && i < list.Count ? list[i] : null;
}
