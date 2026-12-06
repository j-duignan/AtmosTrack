using AtmosTrack.Core.Common;
using AtmosTrack.Core.Dtos;

namespace AtmosTrack.Core.Interfaces;

public interface ILocationRepository
{
    /// <summary>Maximum saved locations per user.</summary>
    public const int MaxPerUser = 20;

    // User-scoped operations: a user can never see or change another user's locations.
    Task<IReadOnlyList<SavedLocationDto>> ListForUserAsync(string userId, CancellationToken ct = default);

    /// <summary>Conflict if the place is already saved or the per-user limit is reached.</summary>
    Task<Result<SavedLocationDto>> AddAsync(string userId, SaveLocationCommand command, CancellationToken ct = default);

    /// <summary>NotFound when the id does not exist OR belongs to another user (indistinguishable by design).</summary>
    Task<Result<bool>> DeleteAsync(string userId, int id, CancellationToken ct = default);

    Task<SavedLocationDto?> GetForUserAsync(string userId, int id, CancellationToken ct = default);

    // System operations for background collection; never expose these through user-facing endpoints.
    Task<SavedLocationDto?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<SavedLocationDto>> ListAllAsync(CancellationToken ct = default);
}
