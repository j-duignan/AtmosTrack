using System.Globalization;
using AtmosTrack.Core.Common;
using AtmosTrack.Core.Dtos;
using AtmosTrack.Core.Interfaces;
using AtmosTrack.Infrastructure.OpenMeteo;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace AtmosTrack.Infrastructure.Caching;

/// <summary>Caches successful weather lookups per location (coordinates rounded to ~1 km). Failures are never cached.</summary>
public sealed class CachedWeatherService(IWeatherService inner, IMemoryCache cache, IOptions<OpenMeteoOptions> options) : IWeatherService
{
    public Task<Result<CurrentWeatherDto>> GetCurrentAsync(double latitude, double longitude, CancellationToken cancellationToken = default) =>
        GetOrAddAsync("current", latitude, longitude, TimeSpan.FromMinutes(options.Value.CurrentCacheMinutes),
            () => inner.GetCurrentAsync(latitude, longitude, cancellationToken));

    public Task<Result<ForecastDto>> GetForecastAsync(double latitude, double longitude, CancellationToken cancellationToken = default) =>
        GetOrAddAsync("forecast", latitude, longitude, TimeSpan.FromMinutes(options.Value.ForecastCacheMinutes),
            () => inner.GetForecastAsync(latitude, longitude, cancellationToken));

    private async Task<Result<T>> GetOrAddAsync<T>(string kind, double lat, double lon, TimeSpan ttl, Func<Task<Result<T>>> factory)
    {
        var key = string.Create(CultureInfo.InvariantCulture, $"wx:{kind}:{lat:0.00}:{lon:0.00}");
        if (cache.TryGetValue(key, out Result<T>? hit) && hit is not null) return hit;

        var result = await factory();
        if (result.IsSuccess) cache.Set(key, result, ttl);
        return result;
    }
}
