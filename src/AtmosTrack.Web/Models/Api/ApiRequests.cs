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
