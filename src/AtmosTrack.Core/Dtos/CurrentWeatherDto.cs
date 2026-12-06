namespace AtmosTrack.Core.Dtos;

/// <summary>Metric units: °C, km/h, hPa, mm, %.</summary>
public sealed record CurrentWeatherDto(
    double Latitude,
    double Longitude,
    string Timezone,
    int UtcOffsetSeconds,
    DateTimeOffset ObservedAtUtc,
    double TemperatureC,
    double? ApparentTemperatureC,
    int? HumidityPercent,
    double? PressureHpa,
    double? WindSpeedKmh,
    int? WindDirectionDegrees,
    double? WindGustKmh,
    double? PrecipitationMm,
    int? CloudCoverPercent,
    bool IsDay,
    int WeatherCode,
    string Description,
    string Icon);
