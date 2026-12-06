using AtmosTrack.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtmosTrack.Core.Services;

public sealed record CollectionJobSummary(int Locations, int ObservationsStored, int ForecastRowsStored, int Failed);

public interface IWeatherCollectionJob
{
    Task<CollectionJobSummary> RunAsync(CancellationToken ct = default);
}

/// <summary>Collects weather for every saved location. One location failing never stops the rest.</summary>
public sealed class WeatherCollectionJob(
    ILocationRepository locations,
    IWeatherCollectionService collector,
    ILogger<WeatherCollectionJob> logger) : IWeatherCollectionJob
{
    public async Task<CollectionJobSummary> RunAsync(CancellationToken ct = default)
    {
        var all = await locations.ListAllAsync(ct);
        int observations = 0, forecastRows = 0, failed = 0;

        // Sequential on purpose: the repositories share one DbContext per run, and the weather
        // cache already collapses requests for the same (rounded) coordinates.
        foreach (var location in all)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var outcome = await collector.CollectAsync(location.Id, ct);
                if (outcome.ObservationStored) observations++;
                forecastRows += outcome.ForecastRowsStored;
                if (outcome.Error is not null) failed++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                failed++;
                logger.LogError(ex, "Collection failed for location {LocationId}", location.Id);
            }
        }

        var summary = new CollectionJobSummary(all.Count, observations, forecastRows, failed);
        logger.LogInformation("Weather collection finished: {Locations} locations, {Observations} observations, {ForecastRows} forecast rows, {Failed} failed",
            summary.Locations, summary.ObservationsStored, summary.ForecastRowsStored, summary.Failed);
        return summary;
    }
}
