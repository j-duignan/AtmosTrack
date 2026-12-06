using System.Globalization;
using AtmosTrack.Core.Common;
using AtmosTrack.Core.Dtos;
using AtmosTrack.Core.Interfaces;
using AtmosTrack.Infrastructure.OpenMeteo;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace AtmosTrack.Infrastructure.Caching;

/// <summary>Caches successful archive lookups; the past rarely changes, so entries live for hours. Failures are never cached.</summary>
public sealed class CachedHistoricalWeatherService(IHistoricalWeatherService inner, IMemoryCache cache, IOptions<OpenMeteoOptions> options) : IHistoricalWeatherService
{
    public async Task<Result<IReadOnlyList<HistoricalDailyDto>>> GetDailyAsync(
        double latitude, double longitude, DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        var key = string.Create(CultureInfo.InvariantCulture, $"hist:{latitude:0.00}:{longitude:0.00}:{from:yyyyMMdd}:{to:yyyyMMdd}");
        if (cache.TryGetValue(key, out Result<IReadOnlyList<HistoricalDailyDto>>? hit) && hit is not null) return hit;

        var result = await inner.GetDailyAsync(latitude, longitude, from, to, cancellationToken);
        if (result.IsSuccess) cache.Set(key, result, TimeSpan.FromHours(options.Value.HistoricalCacheHours));
        return result;
    }
}
