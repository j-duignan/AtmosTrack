using AtmosTrack.Core.Alerts;
using AtmosTrack.Core.Dtos;

namespace AtmosTrack.Core.Interfaces;

public interface IAlertRepository
{
    /// <summary>
    /// Makes the location's active/upcoming alerts mirror <paramref name="candidates"/>: new ones are inserted, changed ones updated,
    /// and ones the latest forecast no longer supports are removed. Alerts that have already expired are left alone as history.
    /// Returns the number of active/upcoming alerts afterwards.
    /// </summary>
    Task<int> SyncAsync(int locationId, IReadOnlyList<AlertCandidate> candidates, DateTime nowUtc, CancellationToken ct = default);

    /// <summary>Active or upcoming alerts for the user's own locations, most severe first.</summary>
    Task<IReadOnlyList<AlertDto>> ListActiveForUserAsync(string userId, DateTime nowUtc, int? locationId = null, CancellationToken ct = default);
}
