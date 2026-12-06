using AtmosTrack.Core.Dtos;
using AtmosTrack.Core.Entities;
using AtmosTrack.Core.Interfaces;
using AtmosTrack.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AtmosTrack.Infrastructure.Repositories;

public sealed class WeatherRepository(AppDbContext db) : IWeatherRepository
{
    public async Task<bool> AddObservationAsync(int locationId, CurrentWeatherDto w, DateTime recordedAtUtc, CancellationToken ct = default)
    {
        var observedAt = w.ObservedAtUtc.UtcDateTime;
        if (await db.WeatherObservations.AnyAsync(o => o.LocationId == locationId && o.ObservedAtUtc == observedAt, ct))
            return false;

        db.WeatherObservations.Add(new WeatherObservation
        {
            LocationId = locationId,
            ObservedAtUtc = observedAt,
            RecordedAtUtc = recordedAtUtc,
            TemperatureC = w.TemperatureC,
            ApparentTemperatureC = w.ApparentTemperatureC,
            HumidityPercent = w.HumidityPercent,
            PressureHpa = w.PressureHpa,
            WindSpeedKmh = w.WindSpeedKmh,
            WindDirectionDegrees = w.WindDirectionDegrees,
            WindGustKmh = w.WindGustKmh,
            PrecipitationMm = w.PrecipitationMm,
            CloudCoverPercent = w.CloudCoverPercent,
            WeatherCode = w.WeatherCode
        });
        return await TrySaveAsync(ct) > 0;
    }

    public async Task<int> AddForecastAsync(int locationId, ForecastDto f, CancellationToken ct = default)
    {
        var issued = f.IssuedAtUtc.UtcDateTime;
        issued = new DateTime(issued.Year, issued.Month, issued.Day, issued.Hour, 0, 0, DateTimeKind.Utc);

        if (await db.WeatherForecasts.AnyAsync(x => x.LocationId == locationId && x.IssuedAtUtc == issued, ct))
            return 0;

        foreach (var h in f.Hourly)
        {
            db.WeatherForecasts.Add(new WeatherForecast
            {
                LocationId = locationId,
                IssuedAtUtc = issued,
                TargetTimeUtc = h.TimeUtc.UtcDateTime,
                TemperatureC = h.TemperatureC,
                HumidityPercent = h.HumidityPercent,
                PrecipitationProbabilityPercent = h.PrecipitationProbabilityPercent,
                PrecipitationMm = h.PrecipitationMm,
                WindSpeedKmh = h.WindSpeedKmh,
                PressureHpa = h.PressureHpa,
                WeatherCode = h.WeatherCode
            });
        }
        return await TrySaveAsync(ct);
    }

    public async Task<IReadOnlyList<ObservationDto>> ListObservationsAsync(int locationId, DateTime fromUtc, DateTime toUtc, int max, CancellationToken ct = default) =>
        await db.WeatherObservations.AsNoTracking()
            .Where(o => o.LocationId == locationId && o.ObservedAtUtc >= fromUtc && o.ObservedAtUtc <= toUtc)
            .OrderBy(o => o.ObservedAtUtc)
            .Take(max)
            .Select(o => new ObservationDto(o.ObservedAtUtc, o.TemperatureC, o.HumidityPercent, o.PressureHpa, o.WindSpeedKmh, o.PrecipitationMm, o.WeatherCode))
            .ToListAsync(ct);

    /// <summary>Saves pending rows; a unique-index violation from a concurrent writer means "already stored", not an error.</summary>
    private async Task<int> TrySaveAsync(CancellationToken ct)
    {
        try
        {
            return await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            return 0;
        }
    }
}
