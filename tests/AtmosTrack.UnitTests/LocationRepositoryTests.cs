using AtmosTrack.Core.Common;
using AtmosTrack.Core.Dtos;
using AtmosTrack.Core.Interfaces;
using AtmosTrack.Infrastructure.Repositories;
using AtmosTrack.UnitTests.Fixtures;

namespace AtmosTrack.UnitTests;

public class LocationRepositoryTests : IDisposable
{
    private readonly TestDb _db = new();

    public void Dispose() => _db.Dispose();

    private LocationRepository Repo() => new(_db.NewContext(), TimeProvider.System);

    private static SaveLocationCommand Cmd(string name = "Paris", double lat = 48.8566, double lon = 2.3522) =>
        new(name, "France", null, lat, lon, "Europe/Paris");

    [Fact]
    public async Task Add_ThenList_ReturnsOnlyOwnersLocations()
    {
        var alice = await _db.AddUserAsync("alice");
        var bob = await _db.AddUserAsync("bob");

        await Repo().AddAsync(alice, Cmd("Paris"));
        await Repo().AddAsync(bob, Cmd("Rome", 41.9, 12.5));

        var aliceList = await Repo().ListForUserAsync(alice);
        Assert.Equal("Paris", Assert.Single(aliceList).Name);
        Assert.Equal("Rome", Assert.Single(await Repo().ListForUserAsync(bob)).Name);
    }

    [Fact]
    public async Task Add_SetsUtcCreatedTimestamp_AndRoundsCoordinates()
    {
        var user = await _db.AddUserAsync();
        var result = await Repo().AddAsync(user, Cmd(lat: 48.856612345, lon: 2.352212345));

        var saved = (await Repo().ListForUserAsync(user)).Single();
        Assert.Equal(DateTimeKind.Utc, saved.CreatedUtc.Kind);
        Assert.Equal(48.8566, saved.Latitude);
        Assert.Equal(2.3522, saved.Longitude);
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Add_SamePlaceTwice_ForSameUser_IsConflict()
    {
        var user = await _db.AddUserAsync();
        await Repo().AddAsync(user, Cmd());
        var second = await Repo().AddAsync(user, Cmd(lat: 48.85661, lon: 2.35221)); // rounds to the same point

        Assert.Equal(ErrorKind.Conflict, second.Error!.Kind);
        Assert.Single(await Repo().ListForUserAsync(user));
    }

    [Fact]
    public async Task Add_SamePlace_ForDifferentUsers_IsAllowed()
    {
        var alice = await _db.AddUserAsync("alice");
        var bob = await _db.AddUserAsync("bob");
        Assert.True((await Repo().AddAsync(alice, Cmd())).IsSuccess);
        Assert.True((await Repo().AddAsync(bob, Cmd())).IsSuccess);
    }

    [Fact]
    public async Task Add_BeyondPerUserLimit_IsConflict()
    {
        var user = await _db.AddUserAsync();
        for (var i = 0; i < ILocationRepository.MaxPerUser; i++)
            Assert.True((await Repo().AddAsync(user, Cmd($"P{i}", i, i))).IsSuccess);

        var over = await Repo().AddAsync(user, Cmd("Over", 60, 60));
        Assert.Equal(ErrorKind.Conflict, over.Error!.Kind);
    }

    [Fact]
    public async Task Delete_OtherUsersLocation_IsNotFound_AndKeepsRow()
    {
        var alice = await _db.AddUserAsync("alice");
        var bob = await _db.AddUserAsync("bob");
        var id = (await Repo().AddAsync(alice, Cmd())).Value!.Id;

        var result = await Repo().DeleteAsync(bob, id);

        Assert.Equal(ErrorKind.NotFound, result.Error!.Kind);
        Assert.Single(await Repo().ListForUserAsync(alice));
    }

    [Fact]
    public async Task Delete_OwnLocation_RemovesIt()
    {
        var user = await _db.AddUserAsync();
        var id = (await Repo().AddAsync(user, Cmd())).Value!.Id;

        Assert.True((await Repo().DeleteAsync(user, id)).IsSuccess);
        Assert.Empty(await Repo().ListForUserAsync(user));
        Assert.Null(await Repo().GetByIdAsync(id));
    }

    [Fact]
    public async Task ListAll_ReturnsEveryUsersLocations()
    {
        var alice = await _db.AddUserAsync("alice");
        var bob = await _db.AddUserAsync("bob");
        await Repo().AddAsync(alice, Cmd("A", 1, 1));
        await Repo().AddAsync(bob, Cmd("B", 2, 2));

        Assert.Equal(2, (await Repo().ListAllAsync()).Count);
    }
}
