namespace AtmosTrack.Core.Entities;

/// <summary>
/// One predicted hour. <see cref="IssuedAtUtc"/> (when the forecast was issued, truncated to the hour) is kept
/// alongside <see cref="TargetTimeUtc"/> so predictions can later be compared with observations.
/// </summary>
public class WeatherForecast
{
    public long Id { get; set; }
    public int LocationId { get; set; }
    public Location? Location { get; set; }

    public DateTime IssuedAtUtc { get; set; }
    public DateTime TargetTimeUtc { get; set; }

    public double? TemperatureC { get; set; }
    public int? HumidityPercent { get; set; }
    public int? PrecipitationProbabilityPercent { get; set; }
    public double? PrecipitationMm { get; set; }
    public double? WindSpeedKmh { get; set; }
    public double? PressureHpa { get; set; }
    public int WeatherCode { get; set; }
}
