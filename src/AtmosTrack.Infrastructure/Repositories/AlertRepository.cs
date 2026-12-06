using AtmosTrack.Core.Alerts;
using AtmosTrack.Core.Dtos;
using AtmosTrack.Core.Entities;
using AtmosTrack.Core.Interfaces;
using AtmosTrack.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AtmosTrack.Infrastructure.Repositories;

public sealed class AlertRepository(AppDbContext db) : IAlertRepository
{
    public async Task<int> SyncAsync(int locationId, IReadOnlyList<AlertCandidate> candidates, DateTime nowUtc, CancellationToken ct = default)
    {
        // One alert per (type, start); if two candidates collide keep the more severe.
        var wanted = candidates
            .GroupBy(c => (c.Type, c.StartsUtc))
            .Select(g => g.OrderByDescending(c => c.Severity).First())
            .ToList();

        var existing = await db.WeatherAlerts
            .Where(a => a.LocationId == locationId && (a.ExpiresUtc == null || a.ExpiresUtc > nowUtc))
            .ToListAsync(ct);

        foreach (var stale in existing.Where(e => !wanted.Any(w => w.Type == e.Type && w.StartsUtc == e.StartsUtc)))
            db.WeatherAlerts.Remove(stale);

        foreach (var w in wanted)
        {
            var current = existing.FirstOrDefault(e => e.Type == w.Type && e.StartsUtc == w.StartsUtc);
            if (current is null)
            {
                db.WeatherAlerts.Add(new WeatherAlert
                {
                    LocationId = locationId, Type = w.Type, Severity = w.Severity, Title = w.Title, Message = w.Message,
                    StartsUtc = w.StartsUtc, ExpiresUtc = w.ExpiresUtc, CreatedUtc = nowUtc
                });
            }
            else
            {
                current.Severity = w.Severity;
                current.Title = w.Title;
                current.Message = w.Message;
                current.ExpiresUtc = w.ExpiresUtc;
            }
        }

        await db.SaveChangesAsync(ct);
        return wanted.Count;
    }

    public async Task<IReadOnlyList<AlertDto>> ListActiveForUserAsync(string userId, DateTime nowUtc, int? locationId = null, CancellationToken ct = default)
    {
        var query = db.WeatherAlerts.AsNoTracking()
            .Where(a => a.Location!.UserId == userId && (a.ExpiresUtc == null || a.ExpiresUtc > nowUtc));
        if (locationId is { } id) query = query.Where(a => a.LocationId == id);

        var rows = await query.Select(a => new
        {
            a.Id, a.LocationId, LocationName = a.Location!.Name, a.Type, a.Severity, a.Title, a.Message, a.StartsUtc, a.ExpiresUtc
        }).ToListAsync(ct);

        // Severity is stored as text, so rank in memory (the set per user is small).
        return rows
            .OrderByDescending(r => r.Severity).ThenBy(r => r.StartsUtc).ThenBy(r => r.LocationName)
            .Select(r => new AlertDto(r.Id, r.LocationId, r.LocationName, r.Type.ToString(), r.Severity.ToString(), r.Title, r.Message, r.StartsUtc, r.ExpiresUtc))
            .ToList();
    }
}
