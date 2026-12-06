using System.ComponentModel.DataAnnotations;

namespace AtmosTrack.Web.Models.Api;

public sealed class CoordinatesRequest
{
    [Required, Range(-90, 90)] public double? Lat { get; init; }
    [Required, Range(-180, 180)] public double? Lon { get; init; }
}

public sealed class LocationSearchRequest
{
    [Required, StringLength(100, MinimumLength = 2)] public string Q { get; init; } = "";
    [Range(1, 20)] public int Count { get; init; } = 10;
}

public sealed class SaveLocationRequest
{
    [Required, StringLength(200, MinimumLength = 1)] public string Name { get; init; } = "";
    [StringLength(100)] public string? Country { get; init; }
    [StringLength(100)] public string? Region { get; init; }
    [Required, Range(-90, 90)] public double? Latitude { get; init; }
    [Required, Range(-180, 180)] public double? Longitude { get; init; }
    [StringLength(64)] public string? Timezone { get; init; }
}
