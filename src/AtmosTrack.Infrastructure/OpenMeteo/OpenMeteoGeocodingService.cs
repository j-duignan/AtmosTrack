using System.Net.Http.Json;
using System.Text.Json;
using AtmosTrack.Core.Common;
using AtmosTrack.Core.Dtos;
using AtmosTrack.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtmosTrack.Infrastructure.OpenMeteo;

public sealed class OpenMeteoGeocodingService(HttpClient http, ILogger<OpenMeteoGeocodingService> logger) : IGeocodingService
{
    public async Task<Result<IReadOnlyList<GeoLocationDto>>> SearchAsync(string query, int maxResults, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
            return Result<IReadOnlyList<GeoLocationDto>>.Fail(ErrorKind.Validation, "Search query is required.");

        var url = $"v1/search?name={Uri.EscapeDataString(query.Trim())}&count={Math.Clamp(maxResults, 1, 100)}&language=en&format=json";
        try
        {
            var response = await http.GetFromJsonAsync<GeocodingResponse>(url, cancellationToken);
            IReadOnlyList<GeoLocationDto> locations = response?.Results?
                .Select(r => new GeoLocationDto(r.Id, r.Name, r.Latitude, r.Longitude, r.Country, r.CountryCode, r.Admin1, r.Timezone, r.Elevation, r.Population))
                .ToList() ?? [];
            return Result<IReadOnlyList<GeoLocationDto>>.Ok(locations);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            if (cancellationToken.IsCancellationRequested) throw;
            logger.LogWarning(ex, "Open-Meteo geocoding request failed for query '{Query}'", query);
            return Result<IReadOnlyList<GeoLocationDto>>.Fail(ErrorKind.ExternalUnavailable, "The location search service is currently unavailable.");
        }
    }
}
