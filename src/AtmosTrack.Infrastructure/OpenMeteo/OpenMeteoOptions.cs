namespace AtmosTrack.Infrastructure.OpenMeteo;

public sealed class OpenMeteoOptions
{
    public const string SectionName = "OpenMeteo";

    public string ForecastBaseUrl { get; set; } = "https://api.open-meteo.com/";
    public string GeocodingBaseUrl { get; set; } = "https://geocoding-api.open-meteo.com/";
    public int CurrentCacheMinutes { get; set; } = 10;
    public int ForecastCacheMinutes { get; set; } = 30;
    public int GeocodingCacheHours { get; set; } = 24;
    public int HourlyForecastHours { get; set; } = 48;
    public int DailyForecastDays { get; set; } = 7;
}
