using AtmosTrack.Core.Common;
using AtmosTrack.Core.Dtos;
using AtmosTrack.Core.Interfaces;
using AtmosTrack.Core.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace AtmosTrack.UnitTests;

public class WeatherCollectionServiceTests
{
    private sealed class FakeLocations(SavedLocationDto? location) : ILocationRepository
    {
        public Task<SavedLocationDto?> GetByIdAsync(int id, CancellationToken ct = default) => Task.FromResult(location);
        public Task<IReadOnlyList<SavedLocationDto>> ListAllAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<SavedLocationDto>> ListForUserAsync(string userId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Result<SavedLocationDto>> AddAsync(string userId, SaveLocationCommand command, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Result<bool>> DeleteAsync(string userId, int id, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class FakeWeather(bool currentOk, bool forecastOk) : IWeatherService
    {
        public Task<Result<CurrentWeatherDto>> GetCurrentAsync(double latitude, double longitude, CancellationToken ct = default) =>
            Task.FromResult(currentOk
                ? Result<CurrentWeatherDto>.Ok(new CurrentWeatherDto(latitude, longitude, "UTC", 0, DateTimeOffset.UnixEpoch, 1, null, null, null, null, null, null, null, null, true, 0, "", ""))
                : Result<CurrentWeatherDto>.Fail(ErrorKind.ExternalUnavailable, "current down"));

        public Task<Result<ForecastDto>> GetForecastAsync(double latitude, double longitude, CancellationToken ct = default) =>
            Task.FromResult(forecastOk
                ? Result<ForecastDto>.Ok(new ForecastDto(latitude, longitude, "UTC", 0, DateTimeOffset.UnixEpoch, [], []))
                : Result<ForecastDto>.Fail(ErrorKind.ExternalUnavailable, "forecast down"));
    }

    private sealed class FakeStore : IWeatherRepository
    {
        public int Observations { get; private set; }
        public int Forecasts { get; private set; }
        public Task<bool> AddObservationAsync(int locationId, CurrentWeatherDto weather, DateTime recordedAtUtc, CancellationToken ct = default) { Observations++; return Task.FromResult(true); }
        public Task<int> AddForecastAsync(int locationId, ForecastDto forecast, CancellationToken ct = default) { Forecasts++; return Task.FromResult(7); }
    }

    private static readonly SavedLocationDto Location = new(1, "Paris", null, null, 48.8, 2.3, null, DateTime.UtcNow);

    private static (WeatherCollectionService Service, FakeStore Store) Create(SavedLocationDto? location, bool currentOk = true, bool forecastOk = true)
    {
        var store = new FakeStore();
        return (new WeatherCollectionService(new FakeLocations(location), new FakeWeather(currentOk, forecastOk), store,
            TimeProvider.System, NullLogger<WeatherCollectionService>.Instance), store);
    }

    [Fact]
    public async Task Collect_Success_StoresObservationAndForecast()
    {
        var (service, store) = Create(Location);
        var outcome = await service.CollectAsync(1);

        Assert.True(outcome.LocationFound);
        Assert.True(outcome.ObservationStored);
        Assert.Equal(7, outcome.ForecastRowsStored);
        Assert.Null(outcome.Error);
        Assert.Equal((1, 1), (store.Observations, store.Forecasts));
    }

    [Fact]
    public async Task Collect_UnknownLocation_ReportsNotFound()
    {
        var (service, store) = Create(null);
        var outcome = await service.CollectAsync(42);

        Assert.False(outcome.LocationFound);
        Assert.Equal((0, 0), (store.Observations, store.Forecasts));
    }

    [Fact]
    public async Task Collect_CurrentFails_StillStoresForecast()
    {
        var (service, store) = Create(Location, currentOk: false);
        var outcome = await service.CollectAsync(1);

        Assert.False(outcome.ObservationStored);
        Assert.Equal(7, outcome.ForecastRowsStored);
        Assert.Contains("current down", outcome.Error);
        Assert.Equal((0, 1), (store.Observations, store.Forecasts));
    }

    [Fact]
    public async Task Collect_ForecastFails_StillStoresObservation()
    {
        var (service, store) = Create(Location, forecastOk: false);
        var outcome = await service.CollectAsync(1);

        Assert.True(outcome.ObservationStored);
        Assert.Equal(0, outcome.ForecastRowsStored);
        Assert.Equal((1, 0), (store.Observations, store.Forecasts));
    }
}
