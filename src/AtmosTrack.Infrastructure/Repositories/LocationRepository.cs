using AtmosTrack.Core.Common;
using AtmosTrack.Core.Dtos;
using AtmosTrack.Core.Entities;
using AtmosTrack.Core.Interfaces;
using AtmosTrack.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AtmosTrack.Infrastructure.Repositories;

public sealed class LocationRepository(AppDbContext db, TimeProvider clock) : ILocationRepository
{
    public async Task<IReadOnlyList<SavedLocationDto>> ListForUserAsync(string userId, CancellationToken ct = default) =>
        await db.Locations.AsNoTracking()
            .Where(l => l.UserId == userId)
            .OrderBy(l => l.Name).ThenBy(l => l.Id)
            .Select(l => ToDto(l))
            .ToListAsync(ct);

    public async Task<Result<SavedLocationDto>> AddAsync(string userId, SaveLocationCommand command, CancellationToken ct = default)
    {
        // Normalise to ~10 m so the same place always maps to the same unique key.
        var lat = Math.Round(command.Latitude, 4);
        var lon = Math.Round(command.Longitude, 4);

        if (await db.Locations.AnyAsync(l => l.UserId == userId && l.Latitude == lat && l.Longitude == lon, ct))
            return Result<SavedLocationDto>.Fail(ErrorKind.Conflict, "This location is already saved.");

        if (await db.Locations.CountAsync(l => l.UserId == userId, ct) >= ILocationRepository.MaxPerUser)
            return Result<SavedLocationDto>.Fail(ErrorKind.Conflict, $"You can save at most {ILocationRepository.MaxPerUser} locations.");

        var entity = new Location
        {
            UserId = userId,
            Name = command.Name.Trim(),
            Country = command.Country?.Trim(),
            Region = command.Region?.Trim(),
            Latitude = lat,
            Longitude = lon,
            Timezone = command.Timezone,
            CreatedUtc = clock.GetUtcNow().UtcDateTime
        };
        db.Locations.Add(entity);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Lost a race with a concurrent identical request; the unique index is the final arbiter.
            return Result<SavedLocationDto>.Fail(ErrorKind.Conflict, "This location is already saved.");
        }
        return Result<SavedLocationDto>.Ok(ToDto(entity));
    }

    public async Task<Result<bool>> DeleteAsync(string userId, int id, CancellationToken ct = default)
    {
        var entity = await db.Locations.FirstOrDefaultAsync(l => l.Id == id && l.UserId == userId, ct);
        if (entity is null) return Result<bool>.Fail(ErrorKind.NotFound, "Location not found.");

        db.Locations.Remove(entity);
        await db.SaveChangesAsync(ct);
        return Result<bool>.Ok(true);
    }

    public async Task<SavedLocationDto?> GetForUserAsync(string userId, int id, CancellationToken ct = default) =>
        await db.Locations.AsNoTracking().Where(l => l.Id == id && l.UserId == userId).Select(l => ToDto(l)).FirstOrDefaultAsync(ct);

    public async Task<SavedLocationDto?> GetByIdAsync(int id, CancellationToken ct = default) =>
        await db.Locations.AsNoTracking().Where(l => l.Id == id).Select(l => ToDto(l)).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<SavedLocationDto>> ListAllAsync(CancellationToken ct = default) =>
        await db.Locations.AsNoTracking().OrderBy(l => l.Id).Select(l => ToDto(l)).ToListAsync(ct);

    private static SavedLocationDto ToDto(Location l) =>
        new(l.Id, l.Name, l.Country, l.Region, l.Latitude, l.Longitude, l.Timezone, l.CreatedUtc);
}
