using AtmosTrack.Core.Alerts;
using AtmosTrack.Core.Common;
using AtmosTrack.Core.Dtos;
using AtmosTrack.Core.Interfaces;
using AtmosTrack.Core.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace AtmosTrack.UnitTests;

public class WeatherCollectionServiceTests
{
    internal sealed class FakeLocations(params SavedLocationDto[] locations) : ILocationRepository
    {
        public Task<SavedLocationDto?> GetByIdAsync(int id, CancellationToken ct = default) => Task.FromResult(locations.FirstOrDefault(l => l.Id == id));
        public Task<IReadOnlyList<SavedLocationDto>> ListAllAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<SavedLocationDto>>(locations);
        public Task<IReadOnlyList<SavedLocationDto>> ListForUserAsync(string userId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Result<SavedLocationDto>> AddAsync(string userId, SaveLocationCommand command, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Result<bool>> DeleteAsync(string userId, int id, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<SavedLocationDto?> GetForUserAsync(string userId, int id, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class FakeWeather(bool currentOk, bool forecastOk, ForecastDto? forecast = null) : IWeatherService
    {
        public Task<Result<CurrentWeatherDto>> GetCurrentAsync(double latitude, double longitude, CancellationToken ct = default) =>
            Task.FromResult(currentOk
                ? Result<CurrentWeatherDto>.Ok(new CurrentWeatherDto(latitude, longitude, "UTC", 0, DateTimeOffset.UnixEpoch, 1, null, null, null, null, null, null, null, null, true, 0, "", ""))
                : Result<CurrentWeatherDto>.Fail(ErrorKind.ExternalUnavailable, "current down"));

        public Task<Result<ForecastDto>> GetForecastAsync(double latitude, double longitude, CancellationToken ct = default) =>
            Task.FromResult(forecastOk
                ? Result<ForecastDto>.Ok(forecast ?? new ForecastDto(latitude, longitude, "UTC", 0, DateTimeOffset.UnixEpoch, [], []))
                : Result<ForecastDto>.Fail(ErrorKind.ExternalUnavailable, "forecast down"));
    }

    private sealed class FakeStore : IWeatherRepository
    {
        public int Observations { get; private set; }
        public int Forecasts { get; private set; }
        public Task<bool> AddObservationAsync(int locationId, CurrentWeatherDto weather, DateTime recordedAtUtc, CancellationToken ct = default) { Observations++; return Task.FromResult(true); }
        public Task<int> AddForecastAsync(int locationId, ForecastDto forecast, CancellationToken ct = default) { Forecasts++; return Task.FromResult(7); }
        public Task<IReadOnlyList<ObservationDto>> ListObservationsAsync(int locationId, DateTime fromUtc, DateTime toUtc, int max, CancellationToken ct = default) => throw new NotSupportedException();
    }

    internal sealed class FakeAlerts : IAlertRepository
    {
        public List<AlertCandidate>? LastCandidates { get; private set; }
        public int Syncs { get; private set; }
        public Task<int> SyncAsync(int locationId, IReadOnlyList<AlertCandidate> candidates, DateTime nowUtc, CancellationToken ct = default)
        {
            Syncs++;
            LastCandidates = candidates.ToList();
            return Task.FromResult(candidates.Count);
        }
        public Task<IReadOnlyList<AlertDto>> ListActiveForUserAsync(string userId, DateTime nowUtc, int? locationId = null, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private static readonly SavedLocationDto Location = new(1, "Paris", null, null, 48.8, 2.3, null, DateTime.UtcNow);

    private static (WeatherCollectionService Service, FakeStore Store, FakeAlerts Alerts) Create(
        SavedLocationDto? location, bool currentOk = true, bool forecastOk = true, ForecastDto? forecast = null)
    {
        var store = new FakeStore();
        var alerts = new FakeAlerts();
        var locations = location is null ? new FakeLocations() : new FakeLocations(location);
        return (new WeatherCollectionService(locations, new FakeWeather(currentOk, forecastOk, forecast), store, alerts,
            TimeProvider.System, NullLogger<WeatherCollectionService>.Instance), store, alerts);
    }

    [Fact]
    public async Task Collect_Success_StoresObservationForecastAndSyncsAlerts()
    {
        var (service, store, alerts) = Create(Location);
        var outcome = await service.CollectAsync(1);

        Assert.True(outcome.LocationFound);
        Assert.True(outcome.ObservationStored);
        Assert.Equal(7, outcome.ForecastRowsStored);
        Assert.Null(outcome.Error);
        Assert.Equal((1, 1, 1), (store.Observations, store.Forecasts, alerts.Syncs));
    }

    [Fact]
    public async Task Collect_UnknownLocation_ReportsNotFound()
    {
        var (service, store, alerts) = Create(null);
        var outcome = await service.CollectAsync(42);

        Assert.False(outcome.LocationFound);
        Assert.Equal((0, 0, 0), (store.Observations, store.Forecasts, alerts.Syncs));
    }

    [Fact]
    public async Task Collect_CurrentFails_StillStoresForecastAndAlerts()
    {
        var (service, store, alerts) = Create(Location, currentOk: false);
        var outcome = await service.CollectAsync(1);

        Assert.False(outcome.ObservationStored);
        Assert.Equal(7, outcome.ForecastRowsStored);
        Assert.Contains("current down", outcome.Error);
        Assert.Equal((0, 1, 1), (store.Observations, store.Forecasts, alerts.Syncs));
    }

    [Fact]
    public async Task Collect_ForecastFails_StillStoresObservation_AndLeavesAlertsUntouched()
    {
        var (service, store, alerts) = Create(Location, forecastOk: false);
        var outcome = await service.CollectAsync(1);

        Assert.True(outcome.ObservationStored);
        Assert.Equal(0, outcome.ForecastRowsStored);
        Assert.Equal((1, 0, 0), (store.Observations, store.Forecasts, alerts.Syncs)); // stale data must not wipe alerts
    }

    [Fact]
    public async Task Collect_DerivesAlertsFromForecast_AndDropsAlreadyExpiredOnes()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var forecast = new ForecastDto(48.8, 2.3, "UTC", 0, DateTimeOffset.UtcNow, [],
        [
            new DailyForecastPointDto(today.AddDays(-2), 41, 20, 0, 0, 10, 5, null, null, 0, "", ""), // expired heat
            new DailyForecastPointDto(today.AddDays(1), 36, 20, 0, 0, 10, 5, null, null, 0, "", "")   // upcoming heat
        ]);
        var (service, _, alerts) = Create(Location, forecast: forecast);

        var outcome = await service.CollectAsync(1);

        var candidate = Assert.Single(alerts.LastCandidates!);
        Assert.Equal(AtmosTrack.Core.Entities.AlertSeverity.Warning, candidate.Severity);
        Assert.Equal(1, outcome.ActiveAlerts);
    }
}
