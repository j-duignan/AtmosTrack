using System.Text.Json.Serialization;

namespace AtmosTrack.Infrastructure.OpenMeteo;

// Wire models for the Open-Meteo APIs. Kept internal so the external shape never leaks into Core.

internal sealed class GeocodingResponse
{
    [JsonPropertyName("results")] public List<GeocodingResult>? Results { get; set; }
}

internal sealed class GeocodingResult
{
    [JsonPropertyName("id")] public long Id { get; set; }
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("latitude")] public double Latitude { get; set; }
    [JsonPropertyName("longitude")] public double Longitude { get; set; }
    [JsonPropertyName("elevation")] public double? Elevation { get; set; }
    [JsonPropertyName("country")] public string? Country { get; set; }
    [JsonPropertyName("country_code")] public string? CountryCode { get; set; }
    [JsonPropertyName("admin1")] public string? Admin1 { get; set; }
    [JsonPropertyName("timezone")] public string? Timezone { get; set; }
    [JsonPropertyName("population")] public long? Population { get; set; }
}

internal sealed class ForecastResponse
{
    [JsonPropertyName("latitude")] public double Latitude { get; set; }
    [JsonPropertyName("longitude")] public double Longitude { get; set; }
    [JsonPropertyName("timezone")] public string? Timezone { get; set; }
    [JsonPropertyName("utc_offset_seconds")] public int UtcOffsetSeconds { get; set; }
    [JsonPropertyName("current")] public CurrentBlock? Current { get; set; }
    [JsonPropertyName("hourly")] public HourlyBlock? Hourly { get; set; }
    [JsonPropertyName("daily")] public DailyBlock? Daily { get; set; }
}

// All times are requested with timeformat=unixtime, i.e. UTC epoch seconds.
internal sealed class CurrentBlock
{
    [JsonPropertyName("time")] public long Time { get; set; }
    [JsonPropertyName("temperature_2m")] public double? Temperature { get; set; }
    [JsonPropertyName("apparent_temperature")] public double? ApparentTemperature { get; set; }
    [JsonPropertyName("relative_humidity_2m")] public double? Humidity { get; set; }
    [JsonPropertyName("pressure_msl")] public double? Pressure { get; set; }
    [JsonPropertyName("wind_speed_10m")] public double? WindSpeed { get; set; }
    [JsonPropertyName("wind_direction_10m")] public double? WindDirection { get; set; }
    [JsonPropertyName("wind_gusts_10m")] public double? WindGusts { get; set; }
    [JsonPropertyName("precipitation")] public double? Precipitation { get; set; }
    [JsonPropertyName("cloud_cover")] public double? CloudCover { get; set; }
    [JsonPropertyName("is_day")] public int? IsDay { get; set; }
    [JsonPropertyName("weather_code")] public int? WeatherCode { get; set; }
}

internal sealed class HourlyBlock
{
    [JsonPropertyName("time")] public List<long> Time { get; set; } = [];
    [JsonPropertyName("temperature_2m")] public List<double?>? Temperature { get; set; }
    [JsonPropertyName("relative_humidity_2m")] public List<double?>? Humidity { get; set; }
    [JsonPropertyName("precipitation_probability")] public List<double?>? PrecipitationProbability { get; set; }
    [JsonPropertyName("precipitation")] public List<double?>? Precipitation { get; set; }
    [JsonPropertyName("wind_speed_10m")] public List<double?>? WindSpeed { get; set; }
    [JsonPropertyName("pressure_msl")] public List<double?>? Pressure { get; set; }
    [JsonPropertyName("weather_code")] public List<int?>? WeatherCode { get; set; }
}

internal sealed class DailyBlock
{
    [JsonPropertyName("time")] public List<long> Time { get; set; } = [];
    [JsonPropertyName("temperature_2m_max")] public List<double?>? TemperatureMax { get; set; }
    [JsonPropertyName("temperature_2m_min")] public List<double?>? TemperatureMin { get; set; }
    [JsonPropertyName("precipitation_sum")] public List<double?>? PrecipitationSum { get; set; }
    [JsonPropertyName("precipitation_probability_max")] public List<double?>? PrecipitationProbabilityMax { get; set; }
    [JsonPropertyName("wind_speed_10m_max")] public List<double?>? WindSpeedMax { get; set; }
    [JsonPropertyName("uv_index_max")] public List<double?>? UvIndexMax { get; set; }
    [JsonPropertyName("sunrise")] public List<long?>? Sunrise { get; set; }
    [JsonPropertyName("sunset")] public List<long?>? Sunset { get; set; }
    [JsonPropertyName("weather_code")] public List<int?>? WeatherCode { get; set; }
}

internal sealed class HistoricalResponse
{
    [JsonPropertyName("daily")] public HistoricalDailyBlock? Daily { get; set; }
}

// The archive API is queried with the default ISO-8601 date strings (yyyy-MM-dd).
internal sealed class HistoricalDailyBlock
{
    [JsonPropertyName("time")] public List<string> Time { get; set; } = [];
    [JsonPropertyName("temperature_2m_max")] public List<double?>? TemperatureMax { get; set; }
    [JsonPropertyName("temperature_2m_min")] public List<double?>? TemperatureMin { get; set; }
    [JsonPropertyName("temperature_2m_mean")] public List<double?>? TemperatureMean { get; set; }
    [JsonPropertyName("precipitation_sum")] public List<double?>? PrecipitationSum { get; set; }
    [JsonPropertyName("wind_speed_10m_max")] public List<double?>? WindSpeedMax { get; set; }
}
