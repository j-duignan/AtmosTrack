using AtmosTrack.Core.Common;
using AtmosTrack.Core.Dtos;

namespace AtmosTrack.Core.Interfaces;

public interface IWeatherService
{
    Task<Result<CurrentWeatherDto>> GetCurrentAsync(double latitude, double longitude, CancellationToken cancellationToken = default);

    /// <summary>Hourly (next 48 hours) and 7-day daily forecast.</summary>
    Task<Result<ForecastDto>> GetForecastAsync(double latitude, double longitude, CancellationToken cancellationToken = default);
}
