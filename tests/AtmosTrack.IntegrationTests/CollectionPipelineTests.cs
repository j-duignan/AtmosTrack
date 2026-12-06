using AtmosTrack.Core.Dtos;
using AtmosTrack.Core.Interfaces;
using AtmosTrack.Core.Services;
using AtmosTrack.Infrastructure;
using AtmosTrack.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace AtmosTrack.IntegrationTests;

/// <summary>
/// Builds the same service graph the Azure Functions Worker uses (AddInfrastructure) and runs the scheduled job through it,
/// so DI wiring and lifetimes are verified without needing the Functions host.
/// </summary>
public class CollectionPipelineTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly ServiceProvider _provider;

    public CollectionPipelineTests()
    {
        _connection.Open();
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = "Server=unused;Database=unused"
        }).Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructure(config);

        // Swap only the outer edges: the database engine and the upstream weather provider.
        services.RemoveAll<DbContextOptions<AppDbContext>>();
        services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
        services.AddDbContext<AppDbContext>(o => o.UseSqlite(_connection));
        services.RemoveAll<IWeatherService>();
        services.AddSingleton<IWeatherService>(new FakeWeather());

        _provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        using var scope = _provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
    }

    public void Dispose()
    {
        _provider.Dispose();
        _connection.Dispose();
    }

    private async Task SeedLocationsAsync(int count)
    {
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = new ApplicationUser { Id = "u1", UserName = "u1", NormalizedUserName = "U1" };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var locations = scope.ServiceProvider.GetRequiredService<ILocationRepository>();
        for (var i = 0; i < count; i++)
            await locations.AddAsync("u1", new SaveLocationCommand($"P{i}", null, null, i * 10, i * 10, null));
    }

    [Fact]
    public async Task ServiceGraph_ResolvesTheJob_WithValidatedScopes()
    {
        using var scope = _provider.CreateScope();
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IWeatherCollectionJob>());
    }

    [Fact]
    public async Task Job_CollectsEveryLocation_AndIsIdempotentOnRerun()
    {
        await SeedLocationsAsync(3);

        CollectionJobSummary first, second;
        using (var scope = _provider.CreateScope())
            first = await scope.ServiceProvider.GetRequiredService<IWeatherCollectionJob>().RunAsync();
        using (var scope = _provider.CreateScope())
            second = await scope.ServiceProvider.GetRequiredService<IWeatherCollectionJob>().RunAsync();

        Assert.Equal(new CollectionJobSummary(3, 3, 9, 0), first);       // 3 observations, 3 hourly rows x 3 locations
        Assert.Equal(new CollectionJobSummary(3, 0, 0, 0), second);      // same observation time and issue hour -> nothing new

        using var check = _provider.CreateScope();
        var db = check.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(3, await db.WeatherObservations.CountAsync());
        Assert.Equal(9, await db.WeatherForecasts.CountAsync());
    }

    [Fact]
    public async Task Job_WithNoLocations_DoesNothing()
    {
        using var scope = _provider.CreateScope();
        var summary = await scope.ServiceProvider.GetRequiredService<IWeatherCollectionJob>().RunAsync();
        Assert.Equal(new CollectionJobSummary(0, 0, 0, 0), summary);
    }

    [Fact]
    public async Task Job_WhenProviderIsDown_ReportsFailuresAndStoresNothing()
    {
        await SeedLocationsAsync(2);
        ((FakeWeather)_provider.GetRequiredService<IWeatherService>()).Fail = true;

        using var scope = _provider.CreateScope();
        var summary = await scope.ServiceProvider.GetRequiredService<IWeatherCollectionJob>().RunAsync();

        Assert.Equal(new CollectionJobSummary(2, 0, 0, 2), summary);
    }
}
