namespace AtmosTrack.Core.Dtos;

/// <summary>One day of reanalysis/archive data from the Historical Weather API (metric units).</summary>
public sealed record HistoricalDailyDto(
    DateOnly Date,
    double? TemperatureMaxC,
    double? TemperatureMinC,
    double? TemperatureMeanC,
    double? PrecipitationSumMm,
    double? WindSpeedMaxKmh);

/// <summary>A stored (tracked) observation for a saved location.</summary>
public sealed record ObservationDto(
    DateTime ObservedAtUtc,
    double TemperatureC,
    int? HumidityPercent,
    double? PressureHpa,
    double? WindSpeedKmh,
    double? PrecipitationMm,
    int WeatherCode);

public sealed record AlertDto(
    long Id,
    int LocationId,
    string LocationName,
    string Type,
    string Severity,
    string Title,
    string Message,
    DateTime StartsUtc,
    DateTime? ExpiresUtc);
