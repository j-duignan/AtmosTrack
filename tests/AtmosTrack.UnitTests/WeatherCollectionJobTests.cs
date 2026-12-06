using AtmosTrack.Core.Dtos;
using AtmosTrack.Core.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace AtmosTrack.UnitTests;

public class WeatherCollectionJobTests
{
    private sealed class ScriptedCollector(Func<int, CollectionOutcome> script) : IWeatherCollectionService
    {
        public List<int> Calls { get; } = [];
        public Task<CollectionOutcome> CollectAsync(int locationId, CancellationToken ct = default)
        {
            Calls.Add(locationId);
            return Task.FromResult(script(locationId));
        }
    }

    private static SavedLocationDto Loc(int id) => new(id, $"L{id}", null, null, id, id, null, DateTime.UtcNow);

    private static WeatherCollectionJob Job(ScriptedCollector collector, params int[] ids) =>
        new(new WeatherCollectionServiceTests.FakeLocations(ids.Select(Loc).ToArray()), collector, NullLogger<WeatherCollectionJob>.Instance);

    [Fact]
    public async Task Run_CollectsEveryLocation_AndSummarises()
    {
        var collector = new ScriptedCollector(_ => new CollectionOutcome(true, true, 48, 0, null));
        var summary = await Job(collector, 1, 2, 3).RunAsync();

        Assert.Equal([1, 2, 3], collector.Calls);
        Assert.Equal(new CollectionJobSummary(3, 3, 144, 0), summary);
    }

    [Fact]
    public async Task Run_OneLocationThrowing_DoesNotStopTheRest()
    {
        var collector = new ScriptedCollector(id => id == 2
            ? throw new InvalidOperationException("db blip")
            : new CollectionOutcome(true, true, 10, 0, null));

        var summary = await Job(collector, 1, 2, 3).RunAsync();

        Assert.Equal([1, 2, 3], collector.Calls);
        Assert.Equal(1, summary.Failed);
        Assert.Equal(2, summary.ObservationsStored);
    }

    [Fact]
    public async Task Run_PartialProviderFailure_CountsAsFailed()
    {
        var collector = new ScriptedCollector(id => new CollectionOutcome(true, false, 0, 0, id == 1 ? "forecast down" : null));
        var summary = await Job(collector, 1, 2).RunAsync();
        Assert.Equal(1, summary.Failed);
    }

    [Fact]
    public async Task Run_NoLocations_IsANoOp()
    {
        var collector = new ScriptedCollector(_ => throw new InvalidOperationException());
        var summary = await Job(collector).RunAsync();
        Assert.Equal(new CollectionJobSummary(0, 0, 0, 0), summary);
    }

    [Fact]
    public async Task Run_Cancelled_Propagates()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var collector = new ScriptedCollector(_ => new CollectionOutcome(true, true, 0, 0, null));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Job(collector, 1).RunAsync(cts.Token));
    }
}
