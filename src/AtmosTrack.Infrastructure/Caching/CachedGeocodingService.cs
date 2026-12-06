using AtmosTrack.Core.Common;
using AtmosTrack.Core.Dtos;
using AtmosTrack.Core.Interfaces;
using AtmosTrack.Infrastructure.OpenMeteo;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace AtmosTrack.Infrastructure.Caching;

/// <summary>Caches successful geocoding lookups. Failures are never cached.</summary>
public sealed class CachedGeocodingService(IGeocodingService inner, IMemoryCache cache, IOptions<OpenMeteoOptions> options) : IGeocodingService
{
    public async Task<Result<IReadOnlyList<GeoLocationDto>>> SearchAsync(string query, int maxResults, CancellationToken cancellationToken = default)
    {
        var key = $"geo:{query.Trim().ToLowerInvariant()}:{maxResults}";
        if (cache.TryGetValue(key, out Result<IReadOnlyList<GeoLocationDto>>? hit) && hit is not null) return hit;

        var result = await inner.SearchAsync(query, maxResults, cancellationToken);
        if (result.IsSuccess) cache.Set(key, result, TimeSpan.FromHours(options.Value.GeocodingCacheHours));
        return result;
    }
}
