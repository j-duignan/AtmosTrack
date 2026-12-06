using System.ComponentModel.DataAnnotations;

namespace AtmosTrack.Web.Models.Api;

public class CoordinatesRequest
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

public sealed class HistoryRequest : CoordinatesRequest
{
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }
}

public sealed class AnalyticsRequest : CoordinatesRequest
{
    [Range(7, 730)] public int Days { get; init; } = 90;
}

public sealed class ObservationsRequest
{
    public DateTime? From { get; init; }
    public DateTime? To { get; init; }
}
