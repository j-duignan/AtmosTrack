namespace AtmosTrack.Core.Weather;

/// <summary>Maps WMO weather interpretation codes (as used by Open-Meteo) to a description and an icon key.</summary>
public static class WeatherCodeMapper
{
    public static (string Description, string Icon) Describe(int code, bool isDay = true) => code switch
    {
        0 => isDay ? ("Clear sky", "clear-day") : ("Clear sky", "clear-night"),
        1 => isDay ? ("Mainly clear", "clear-day") : ("Mainly clear", "clear-night"),
        2 => isDay ? ("Partly cloudy", "partly-cloudy-day") : ("Partly cloudy", "partly-cloudy-night"),
        3 => ("Overcast", "cloudy"),
        45 => ("Fog", "fog"),
        48 => ("Depositing rime fog", "fog"),
        51 => ("Light drizzle", "drizzle"),
        53 => ("Moderate drizzle", "drizzle"),
        55 => ("Dense drizzle", "drizzle"),
        56 => ("Light freezing drizzle", "sleet"),
        57 => ("Dense freezing drizzle", "sleet"),
        61 => ("Slight rain", "rain"),
        63 => ("Moderate rain", "rain"),
        65 => ("Heavy rain", "rain-heavy"),
        66 => ("Light freezing rain", "sleet"),
        67 => ("Heavy freezing rain", "sleet"),
        71 => ("Slight snow", "snow"),
        73 => ("Moderate snow", "snow"),
        75 => ("Heavy snow", "snow-heavy"),
        77 => ("Snow grains", "snow"),
        80 => ("Slight rain showers", "showers"),
        81 => ("Moderate rain showers", "showers"),
        82 => ("Violent rain showers", "rain-heavy"),
        85 => ("Slight snow showers", "snow"),
        86 => ("Heavy snow showers", "snow-heavy"),
        95 => ("Thunderstorm", "thunderstorm"),
        96 => ("Thunderstorm with slight hail", "thunderstorm"),
        99 => ("Thunderstorm with heavy hail", "thunderstorm"),
        _ => ("Unknown", "unknown")
    };
}
