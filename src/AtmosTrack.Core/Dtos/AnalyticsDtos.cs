namespace AtmosTrack.Core.Dtos;

public sealed record DatedValue(DateOnly Date, double Value);

public sealed record MonthlyTemperatureDto(string Month, int Days, double MeanC, double MeanMaxC, double MeanMinC);

/// <param name="TrendCPer30Days">Least-squares slope of the daily mean temperature in °C per 30 days. Null with fewer than 14 days of data.</param>
public sealed record TemperatureAnalyticsDto(
    DateOnly From,
    DateOnly To,
    int DaysWithData,
    double? MeanC,
    double? MeanMaxC,
    double? MeanMinC,
    DatedValue? Warmest,
    DatedValue? Coldest,
    double? TrendCPer30Days,
    IReadOnlyList<MonthlyTemperatureDto> Monthly,
    IReadOnlyList<HistoricalDailyDto> Daily);

public sealed record MonthlyRainfallDto(string Month, int Days, double TotalMm, int RainyDays);

/// <param name="RainyDays">Days with at least 1 mm of precipitation.</param>
public sealed record RainfallAnalyticsDto(
    DateOnly From,
    DateOnly To,
    int DaysWithData,
    double TotalMm,
    double MeanDailyMm,
    int RainyDays,
    DatedValue? Wettest,
    int LongestDrySpellDays,
    IReadOnlyList<MonthlyRainfallDto> Monthly,
    IReadOnlyList<DatedValue> Daily);
