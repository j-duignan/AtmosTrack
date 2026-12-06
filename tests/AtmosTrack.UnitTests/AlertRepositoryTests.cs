using AtmosTrack.Core.Alerts;
using AtmosTrack.Core.Dtos;
using AtmosTrack.Core.Entities;
using AtmosTrack.Infrastructure.Repositories;
using AtmosTrack.UnitTests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace AtmosTrack.UnitTests;

public class AlertRepositoryTests : IDisposable
{
    private readonly TestDb _db = new();
    private static readonly DateTime Now = new(2026, 12, 7, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Today = new(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc);

    public void Dispose() => _db.Dispose();

    private AlertRepository Repo() => new(_db.NewContext());

    private async Task<(string UserId, int LocationId)> NewLocationAsync(string user = "user", string name = "Paris", double lat = 48.8)
    {
        var userId = await _db.AddUserAsync(user);
        var location = await new LocationRepository(_db.NewContext(), TimeProvider.System)
            .AddAsync(userId, new SaveLocationCommand(name, null, null, lat, 2.3, null));
        return (userId, location.Value!.Id);
    }

    private static AlertCandidate Heat(AlertSeverity severity = AlertSeverity.Warning, int dayOffset = 0, string message = "hot") =>
        new(AlertType.HighTemperature, severity, "High temperature", message, Today.AddDays(dayOffset), Today.AddDays(dayOffset + 1));

    [Fact]
    public async Task Sync_InsertsNewAlerts()
    {
        var (user, loc) = await NewLocationAsync();

        var active = await Repo().SyncAsync(loc, [Heat(), Heat(dayOffset: 1)], Now);

        Assert.Equal(2, active);
        Assert.Equal(2, (await Repo().ListActiveForUserAsync(user, Now)).Count);
    }

    [Fact]
    public async Task Sync_SameAlertTwice_UpdatesInsteadOfDuplicating()
    {
        var (user, loc) = await NewLocationAsync();
        await Repo().SyncAsync(loc, [Heat(AlertSeverity.Advisory, message: "first")], Now);
        await Repo().SyncAsync(loc, [Heat(AlertSeverity.Severe, message: "second")], Now.AddMinutes(30));

        var alert = Assert.Single(await Repo().ListActiveForUserAsync(user, Now));
        Assert.Equal("Severe", alert.Severity);
        Assert.Equal("second", alert.Message);
        await using var db = _db.NewContext();
        Assert.Equal(Now, (await db.WeatherAlerts.SingleAsync()).CreatedUtc); // creation time preserved
    }

    [Fact]
    public async Task Sync_RemovesUpcomingAlertsTheForecastNoLongerSupports()
    {
        var (user, loc) = await NewLocationAsync();
        await Repo().SyncAsync(loc, [Heat(dayOffset: 0), Heat(dayOffset: 1)], Now);

        await Repo().SyncAsync(loc, [Heat(dayOffset: 0)], Now.AddHours(1));

        var alert = Assert.Single(await Repo().ListActiveForUserAsync(user, Now));
        Assert.Equal(Today, alert.StartsUtc);
    }

    [Fact]
    public async Task Sync_EmptyCandidates_ClearsActiveAlerts()
    {
        var (user, loc) = await NewLocationAsync();
        await Repo().SyncAsync(loc, [Heat()], Now);

        Assert.Equal(0, await Repo().SyncAsync(loc, [], Now.AddHours(1)));
        Assert.Empty(await Repo().ListActiveForUserAsync(user, Now));
    }

    [Fact]
    public async Task Sync_KeepsExpiredAlertsAsHistory()
    {
        var (_, loc) = await NewLocationAsync();
        await Repo().SyncAsync(loc, [Heat(dayOffset: 0)], Now);

        // Next day: the old alert has expired and must not be deleted by a sync that no longer mentions it.
        await Repo().SyncAsync(loc, [], Now.AddDays(1));

        await using var db = _db.NewContext();
        Assert.Equal(1, await db.WeatherAlerts.CountAsync());
    }

    [Fact]
    public async Task Sync_DuplicateCandidates_KeepsTheMoreSevere()
    {
        var (user, loc) = await NewLocationAsync();
        await Repo().SyncAsync(loc, [Heat(AlertSeverity.Advisory), Heat(AlertSeverity.Severe)], Now);

        Assert.Equal("Severe", Assert.Single(await Repo().ListActiveForUserAsync(user, Now)).Severity);
    }

    [Fact]
    public async Task List_ExcludesExpiredAlerts()
    {
        var (user, loc) = await NewLocationAsync();
        await Repo().SyncAsync(loc, [Heat(dayOffset: 0)], Now);

        Assert.Empty(await Repo().ListActiveForUserAsync(user, Now.AddDays(1)));
    }

    [Fact]
    public async Task List_OnlyReturnsTheCallersAlerts()
    {
        var (alice, aliceLoc) = await NewLocationAsync("alice", "Paris", 48.8);
        var (bob, bobLoc) = await NewLocationAsync("bob", "Rome", 41.9);
        await Repo().SyncAsync(aliceLoc, [Heat()], Now);
        await Repo().SyncAsync(bobLoc, [Heat()], Now);

        var aliceAlerts = await Repo().ListActiveForUserAsync(alice, Now);
        Assert.Equal("Paris", Assert.Single(aliceAlerts).LocationName);
        Assert.Equal("Rome", Assert.Single(await Repo().ListActiveForUserAsync(bob, Now)).LocationName);
        Assert.Empty(await Repo().ListActiveForUserAsync("someone-else", Now));
    }

    [Fact]
    public async Task List_OrdersMostSevereFirst_AndCanFilterByLocation()
    {
        var (user, loc) = await NewLocationAsync();
        await Repo().SyncAsync(loc, [Heat(AlertSeverity.Advisory, 0), Heat(AlertSeverity.Severe, 1), Heat(AlertSeverity.Warning, 2)], Now);

        var list = await Repo().ListActiveForUserAsync(user, Now);
        Assert.Equal(["Severe", "Warning", "Advisory"], list.Select(a => a.Severity));

        Assert.Empty(await Repo().ListActiveForUserAsync(user, Now, locationId: loc + 100));
        Assert.Equal(3, (await Repo().ListActiveForUserAsync(user, Now, locationId: loc)).Count);
    }

    [Fact]
    public async Task AlertStoredWithTypeAsText_AndUtcTimes()
    {
        var (_, loc) = await NewLocationAsync();
        await Repo().SyncAsync(loc, [Heat()], Now);

        await using var db = _db.NewContext();
        var row = await db.WeatherAlerts.SingleAsync();
        Assert.Equal(DateTimeKind.Utc, row.StartsUtc.Kind);
        Assert.Equal(DateTimeKind.Utc, row.ExpiresUtc!.Value.Kind);
        var raw = await db.Database.SqlQueryRaw<string>("select Type as Value from WeatherAlerts").SingleAsync();
        Assert.Equal("HighTemperature", raw);
    }
}
