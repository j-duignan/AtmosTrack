using AtmosTrack.Core.Common;
using AtmosTrack.Core.Dtos;

namespace AtmosTrack.Core.Interfaces;

public interface IHistoricalWeatherService
{
    /// <summary>Daily historical data for an inclusive date range. Recent days the archive has not yet published come back with null values.</summary>
    Task<Result<IReadOnlyList<HistoricalDailyDto>>> GetDailyAsync(double latitude, double longitude, DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
}
