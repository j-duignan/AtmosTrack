namespace AtmosTrack.Core.Dtos;

public sealed record HourlyForecastPointDto(
    DateTimeOffset TimeUtc,
    double? TemperatureC,
    int? HumidityPercent,
    int? PrecipitationProbabilityPercent,
    double? PrecipitationMm,
    double? WindSpeedKmh,
    double? PressureHpa,
    int WeatherCode,
    string Description,
    string Icon);

public sealed record DailyForecastPointDto(
    DateOnly Date,
    double? TemperatureMaxC,
    double? TemperatureMinC,
    double? PrecipitationSumMm,
    int? PrecipitationProbabilityMaxPercent,
    double? WindSpeedMaxKmh,
    double? UvIndexMax,
    DateTimeOffset? SunriseUtc,
    DateTimeOffset? SunsetUtc,
    int WeatherCode,
    string Description,
    string Icon);

/// <param name="IssuedAtUtc">When this forecast was retrieved; preserved so forecast accuracy can be analysed later.</param>
public sealed record ForecastDto(
    double Latitude,
    double Longitude,
    string Timezone,
    int UtcOffsetSeconds,
    DateTimeOffset IssuedAtUtc,
    IReadOnlyList<HourlyForecastPointDto> Hourly,
    IReadOnlyList<DailyForecastPointDto> Daily);
