namespace AtmosTrack.Core.Entities;

public enum AlertType
{
    HighTemperature,
    LowTemperature,
    HeavyRain,
    StrongWind,
    Thunderstorm,
    HeavySnow
}

public enum AlertSeverity
{
    Advisory,
    Warning,
    Severe
}

public class WeatherAlert
{
    public long Id { get; set; }
    public int LocationId { get; set; }
    public Location? Location { get; set; }

    public AlertType Type { get; set; }
    public AlertSeverity Severity { get; set; }
    public string Title { get; set; } = "";
    public string Message { get; set; } = "";

    /// <summary>Start of the period the alert applies to (UTC). With <see cref="Type"/> it identifies an alert uniquely per location.</summary>
    public DateTime StartsUtc { get; set; }
    public DateTime? ExpiresUtc { get; set; }
    public DateTime CreatedUtc { get; set; }
}
