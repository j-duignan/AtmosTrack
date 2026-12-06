using AtmosTrack.Core.Common;
using AtmosTrack.Core.Dtos;
using AtmosTrack.Core.Interfaces;
using AtmosTrack.Infrastructure.Caching;
using AtmosTrack.Infrastructure.OpenMeteo;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace AtmosTrack.UnitTests;

public class CachingTests
{
    private sealed class CountingWeather(bool succeed = true) : IWeatherService
    {
        public int CurrentCalls { get; private set; }

        public Task<Result<CurrentWeatherDto>> GetCurrentAsync(double latitude, double longitude, CancellationToken ct = default)
        {
            CurrentCalls++;
            return Task.FromResult(succeed
                ? Result<CurrentWeatherDto>.Ok(new CurrentWeatherDto(latitude, longitude, "UTC", 0, DateTimeOffset.UnixEpoch,
                    10, null, null, null, null, null, null, null, null, true, 0, "Clear sky", "clear-day"))
                : Result<CurrentWeatherDto>.Fail(ErrorKind.ExternalUnavailable, "down"));
        }

        public Task<Result<ForecastDto>> GetForecastAsync(double latitude, double longitude, CancellationToken ct = default) =>
            throw new NotSupportedException();
    }

    private static CachedWeatherService Create(CountingWeather inner) =>
        new(inner, new MemoryCache(new MemoryCacheOptions()), Options.Create(new OpenMeteoOptions()));

    [Fact]
    public async Task NearbyCoordinates_ShareCacheEntry()
    {
        var inner = new CountingWeather();
        var cached = Create(inner);

        await cached.GetCurrentAsync(51.5001, -0.1201);
        await cached.GetCurrentAsync(51.5049, -0.1249); // both round to 51.50 / -0.12

        Assert.Equal(1, inner.CurrentCalls);
    }

    [Fact]
    public async Task DistantCoordinates_AreCachedSeparately()
    {
        var inner = new CountingWeather();
        var cached = Create(inner);

        await cached.GetCurrentAsync(51.5, -0.12);
        await cached.GetCurrentAsync(40.7, -74.0);

        Assert.Equal(2, inner.CurrentCalls);
    }

    [Fact]
    public async Task Failures_AreNotCached()
    {
        var inner = new CountingWeather(succeed: false);
        var cached = Create(inner);

        await cached.GetCurrentAsync(1, 1);
        await cached.GetCurrentAsync(1, 1);

        Assert.Equal(2, inner.CurrentCalls);
    }
}
