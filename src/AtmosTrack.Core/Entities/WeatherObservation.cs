namespace AtmosTrack.Core.Entities;

/// <summary>An actual measured/analysed condition. Never holds predictions; see <see cref="WeatherForecast"/>.</summary>
public class WeatherObservation
{
    public long Id { get; set; }
    public int LocationId { get; set; }
    public Location? Location { get; set; }

    /// <summary>When the provider says the conditions were observed (UTC). Unique per location.</summary>
    public DateTime ObservedAtUtc { get; set; }
    /// <summary>When AtmosTrack stored the row (UTC).</summary>
    public DateTime RecordedAtUtc { get; set; }

    public double TemperatureC { get; set; }
    public double? ApparentTemperatureC { get; set; }
    public int? HumidityPercent { get; set; }
    public double? PressureHpa { get; set; }
    public double? WindSpeedKmh { get; set; }
    public int? WindDirectionDegrees { get; set; }
    public double? WindGustKmh { get; set; }
    public double? PrecipitationMm { get; set; }
    public int? CloudCoverPercent { get; set; }
    public int WeatherCode { get; set; }
}
