using AtmosTrack.Core.Interfaces;
using AtmosTrack.Core.Services;
using AtmosTrack.Infrastructure.Caching;
using AtmosTrack.Infrastructure.OpenMeteo;
using AtmosTrack.Infrastructure.Persistence;
using AtmosTrack.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace AtmosTrack.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "DefaultConnection";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<OpenMeteoOptions>(configuration.GetSection(OpenMeteoOptions.SectionName));
        services.AddMemoryCache();
        services.TryAddSingleton(TimeProvider.System);

        services.AddHttpClient<OpenMeteoGeocodingService>((sp, client) =>
                client.BaseAddress = new Uri(sp.GetRequiredService<IOptions<OpenMeteoOptions>>().Value.GeocodingBaseUrl))
            .AddStandardResilienceHandler();
        services.AddHttpClient<OpenMeteoWeatherService>((sp, client) =>
                client.BaseAddress = new Uri(sp.GetRequiredService<IOptions<OpenMeteoOptions>>().Value.ForecastBaseUrl))
            .AddStandardResilienceHandler();

        // Public interfaces resolve to the caching decorators wrapping the HTTP-backed implementations.
        services.AddScoped<IGeocodingService>(sp => new CachedGeocodingService(
            sp.GetRequiredService<OpenMeteoGeocodingService>(),
            sp.GetRequiredService<IMemoryCache>(),
            sp.GetRequiredService<IOptions<OpenMeteoOptions>>()));
        services.AddScoped<IWeatherService>(sp => new CachedWeatherService(
            sp.GetRequiredService<OpenMeteoWeatherService>(),
            sp.GetRequiredService<IMemoryCache>(),
            sp.GetRequiredService<IOptions<OpenMeteoOptions>>()));

        services.AddHttpClient<OpenMeteoHistoricalService>((sp, client) =>
                client.BaseAddress = new Uri(sp.GetRequiredService<IOptions<OpenMeteoOptions>>().Value.HistoricalBaseUrl))
            .AddStandardResilienceHandler();
        services.AddScoped<IHistoricalWeatherService>(sp => new CachedHistoricalWeatherService(
            sp.GetRequiredService<OpenMeteoHistoricalService>(),
            sp.GetRequiredService<IMemoryCache>(),
            sp.GetRequiredService<IOptions<OpenMeteoOptions>>()));

        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' is not configured.");
        services.AddDbContext<AppDbContext>(o => o.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));

        services.AddScoped<ILocationRepository, LocationRepository>();
        services.AddScoped<IWeatherRepository, WeatherRepository>();
        services.AddScoped<IAlertRepository, AlertRepository>();
        services.AddScoped<IWeatherCollectionService, WeatherCollectionService>();
        services.AddScoped<IWeatherCollectionJob, WeatherCollectionJob>();

        return services;
    }
}
