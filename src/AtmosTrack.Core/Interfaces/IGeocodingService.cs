using AtmosTrack.Core.Common;
using AtmosTrack.Core.Dtos;

namespace AtmosTrack.Core.Interfaces;

public interface IGeocodingService
{
    /// <summary>Searches worldwide locations by name. An empty list is a successful "no matches" result.</summary>
    Task<Result<IReadOnlyList<GeoLocationDto>>> SearchAsync(string query, int maxResults, CancellationToken cancellationToken = default);
}
