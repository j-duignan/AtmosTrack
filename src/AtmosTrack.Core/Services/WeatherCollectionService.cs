using AtmosTrack.Core.Alerts;
using AtmosTrack.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtmosTrack.Core.Services;

public sealed record CollectionOutcome(bool LocationFound, bool ObservationStored, int ForecastRowsStored, int ActiveAlerts, string? Error);

public interface IWeatherCollectionService
{
    Task<CollectionOutcome> CollectAsync(int locationId, CancellationToken ct = default);
}

/// <summary>Fetches current weather and forecast for a saved location, persists them (deduplicated) and refreshes its alerts.</summary>
public sealed class WeatherCollectionService(
    ILocationRepository locations,
    IWeatherService weather,
    IWeatherRepository store,
    IAlertRepository alerts,
    TimeProvider clock,
    ILogger<WeatherCollectionService> logger) : IWeatherCollectionService
{
    public async Task<CollectionOutcome> CollectAsync(int locationId, CancellationToken ct = default)
    {
        var location = await locations.GetByIdAsync(locationId, ct);
        if (location is null) return new CollectionOutcome(false, false, 0, 0, "Location not found.");

        var now = clock.GetUtcNow().UtcDateTime;
        var errors = new List<string>();
        var observationStored = false;
        var forecastRows = 0;
        var activeAlerts = 0;

        var current = await weather.GetCurrentAsync(location.Latitude, location.Longitude, ct);
        if (current.IsSuccess)
            observationStored = await store.AddObservationAsync(locationId, current.Value!, now, ct);
        else
            errors.Add(current.Error!.Message);

        var forecast = await weather.GetForecastAsync(location.Latitude, location.Longitude, ct);
        if (forecast.IsSuccess)
        {
            forecastRows = await store.AddForecastAsync(locationId, forecast.Value!, ct);
            // Alerts are re-derived from every successful forecast, so they follow the latest outlook.
            var candidates = AlertEvaluator.Evaluate(forecast.Value!).Where(c => c.ExpiresUtc > now).ToList();
            activeAlerts = await alerts.SyncAsync(locationId, candidates, now, ct);
        }
        else
            errors.Add(forecast.Error!.Message);

        if (errors.Count > 0)
            logger.LogWarning("Collection for location {LocationId} partly failed: {Errors}", locationId, string.Join("; ", errors));

        return new CollectionOutcome(true, observationStored, forecastRows, activeAlerts, errors.Count > 0 ? string.Join(" ", errors) : null);
    }
}
