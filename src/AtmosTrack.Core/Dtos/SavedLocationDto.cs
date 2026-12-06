namespace AtmosTrack.Core.Dtos;

public sealed record SavedLocationDto(
    int Id,
    string Name,
    string? Country,
    string? Region,
    double Latitude,
    double Longitude,
    string? Timezone,
    DateTime CreatedUtc);

public sealed record SaveLocationCommand(
    string Name,
    string? Country,
    string? Region,
    double Latitude,
    double Longitude,
    string? Timezone);
