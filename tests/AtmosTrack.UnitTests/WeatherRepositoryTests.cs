using AtmosTrack.Core.Dtos;
using AtmosTrack.Core.Entities;
using AtmosTrack.Infrastructure.Repositories;
using AtmosTrack.UnitTests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace AtmosTrack.UnitTests;

public class WeatherRepositoryTests : IDisposable
{
    private readonly TestDb _db = new();
    private static readonly DateTimeOffset T0 = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    public void Dispose() => _db.Dispose();

    private async Task<int> NewLocationAsync()
    {
        var user = await _db.AddUserAsync();
        var result = await new LocationRepository(_db.NewContext(), TimeProvider.System)
            .AddAsync(user, new SaveLocationCommand("Paris", null, null, 48.8566, 2.3522, null));
        return result.Value!.Id;
    }

    private WeatherRepository Repo() => new(_db.NewContext());

    private static CurrentWeatherDto Current(DateTimeOffset observed, double temp = 12) =>
        new(48.8566, 2.3522, "UTC", 0, observed, temp, 10, 70, 1012, 15, 200, 25, 0.2, 40, true, 3, "Overcast", "cloudy");

    private static ForecastDto Forecast(DateTimeOffset issued, int hours = 4) =>
        new(48.8566, 2.3522, "UTC", 0, issued,
            Enumerable.Range(1, hours).Select(i => new HourlyForecastPointDto(issued.AddHours(i), 10 + i, 60, 20, 0.1, 12, 1010, 2, "Partly cloudy", "partly-cloudy-day")).ToList(),
            []);

    [Fact]
    public async Task AddObservation_StoresValuesAndUtcTimes()
    {
        var id = await NewLocationAsync();
        var stored = await Repo().AddObservationAsync(id, Current(T0, 12.3), T0.UtcDateTime.AddMinutes(1));

        Assert.True(stored);
        await using var db = _db.NewContext();
        var row = await db.WeatherObservations.SingleAsync();
        Assert.Equal(12.3, row.TemperatureC);
        Assert.Equal(T0.UtcDateTime, row.ObservedAtUtc);
        Assert.Equal(DateTimeKind.Utc, row.ObservedAtUtc.Kind);
        Assert.Equal(DateTimeKind.Utc, row.RecordedAtUtc.Kind);
    }

    [Fact]
    public async Task AddObservation_Duplicate_IsIgnored()
    {
        var id = await NewLocationAsync();
        Assert.True(await Repo().AddObservationAsync(id, Current(T0, 12), T0.UtcDateTime));
        Assert.False(await Repo().AddObservationAsync(id, Current(T0, 99), T0.UtcDateTime));

        await using var db = _db.NewContext();
        Assert.Equal(12, (await db.WeatherObservations.SingleAsync()).TemperatureC); // first write wins
    }

    [Fact]
    public async Task AddObservation_DatabaseRejectsDuplicates_EvenBypassingTheRepository()
    {
        var id = await NewLocationAsync();
        await using var db = _db.NewContext();
        db.WeatherObservations.Add(new WeatherObservation { LocationId = id, ObservedAtUtc = T0.UtcDateTime, RecordedAtUtc = T0.UtcDateTime });
        db.WeatherObservations.Add(new WeatherObservation { LocationId = id, ObservedAtUtc = T0.UtcDateTime, RecordedAtUtc = T0.UtcDateTime });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task AddObservation_DifferentTimes_AreBothStored()
    {
        var id = await NewLocationAsync();
        await Repo().AddObservationAsync(id, Current(T0), T0.UtcDateTime);
        await Repo().AddObservationAsync(id, Current(T0.AddMinutes(15)), T0.UtcDateTime);

        await using var db = _db.NewContext();
        Assert.Equal(2, await db.WeatherObservations.CountAsync());
    }

    [Fact]
    public async Task AddForecast_StoresHourlyRows_WithIssueTimeTruncatedToHour()
    {
        var id = await NewLocationAsync();
        var issued = new DateTimeOffset(2026, 12, 6, 12, 47, 30, TimeSpan.Zero);

        var inserted = await Repo().AddForecastAsync(id, Forecast(issued, 4));

        Assert.Equal(4, inserted);
        await using var db = _db.NewContext();
        var rows = await db.WeatherForecasts.OrderBy(f => f.TargetTimeUtc).ToListAsync();
        Assert.All(rows, r => Assert.Equal(new DateTime(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc), r.IssuedAtUtc));
        Assert.Equal(issued.UtcDateTime.AddHours(1), rows[0].TargetTimeUtc);
        Assert.All(rows, r => Assert.True(r.TargetTimeUtc > r.IssuedAtUtc));
    }

    [Fact]
    public async Task AddForecast_SameIssueHour_IsNotStoredTwice()
    {
        var id = await NewLocationAsync();
        Assert.Equal(4, await Repo().AddForecastAsync(id, Forecast(T0.AddMinutes(5))));
        Assert.Equal(0, await Repo().AddForecastAsync(id, Forecast(T0.AddMinutes(40))));

        await using var db = _db.NewContext();
        Assert.Equal(4, await db.WeatherForecasts.CountAsync());
    }

    [Fact]
    public async Task AddForecast_NextIssueHour_KeepsBothIssuesForAccuracyAnalysis()
    {
        var id = await NewLocationAsync();
        await Repo().AddForecastAsync(id, Forecast(T0));
        await Repo().AddForecastAsync(id, Forecast(T0.AddHours(1)));

        await using var db = _db.NewContext();
        Assert.Equal(2, await db.WeatherForecasts.Select(f => f.IssuedAtUtc).Distinct().CountAsync());
        // The same target hour is predicted by both issues, which is what accuracy analysis compares.
        var target = T0.UtcDateTime.AddHours(2);
        Assert.Equal(2, await db.WeatherForecasts.CountAsync(f => f.TargetTimeUtc == target));
    }

    [Fact]
    public async Task DeletingLocation_CascadesToCollectedData()
    {
        var id = await NewLocationAsync();
        await Repo().AddObservationAsync(id, Current(T0), T0.UtcDateTime);
        await Repo().AddForecastAsync(id, Forecast(T0));

        await using (var db = _db.NewContext())
        {
            db.Locations.Remove(await db.Locations.SingleAsync());
            await db.SaveChangesAsync();
        }

        await using var check = _db.NewContext();
        Assert.Equal(0, await check.WeatherObservations.CountAsync());
        Assert.Equal(0, await check.WeatherForecasts.CountAsync());
    }
}
