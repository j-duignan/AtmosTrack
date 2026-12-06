namespace AtmosTrack.Core.Entities;

/// <summary>A place a user has saved. Owned by exactly one user; all access must be scoped by <see cref="UserId"/>.</summary>
public class Location
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Country { get; set; }
    public string? Region { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string? Timezone { get; set; }
    public DateTime CreatedUtc { get; set; }

    public List<WeatherObservation> Observations { get; set; } = [];
    public List<WeatherForecast> Forecasts { get; set; } = [];
    public List<WeatherAlert> Alerts { get; set; } = [];
}
