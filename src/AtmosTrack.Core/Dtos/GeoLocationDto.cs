namespace AtmosTrack.Core.Dtos;

public sealed record GeoLocationDto(
    long Id,
    string Name,
    double Latitude,
    double Longitude,
    string? Country,
    string? CountryCode,
    string? Region,
    string? Timezone,
    double? Elevation,
    long? Population);
