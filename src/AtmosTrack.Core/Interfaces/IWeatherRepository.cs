using AtmosTrack.Core.Dtos;

namespace AtmosTrack.Core.Interfaces;

public interface IWeatherRepository
{
    /// <summary>Stores an observation. Returns false (and stores nothing) if that location/time already exists.</summary>
    Task<bool> AddObservationAsync(int locationId, CurrentWeatherDto weather, DateTime recordedAtUtc, CancellationToken ct = default);

    /// <summary>
    /// Stores the hourly points of a forecast keyed by its issue hour. Returns the number of rows inserted;
    /// 0 if a forecast for that location and issue hour is already stored.
    /// </summary>
    Task<int> AddForecastAsync(int locationId, ForecastDto forecast, CancellationToken ct = default);


    /// <summary>Stored observations for a location in [fromUtc, toUtc], oldest first, capped at <paramref name="max"/> rows.</summary>
    Task<IReadOnlyList<ObservationDto>> ListObservationsAsync(int locationId, DateTime fromUtc, DateTime toUtc, int max, CancellationToken ct = default);
}
