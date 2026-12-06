using AtmosTrack.Core.Weather;

namespace AtmosTrack.UnitTests;

public class WeatherCodeMapperTests
{
    [Theory]
    [InlineData(0, true, "Clear sky", "clear-day")]
    [InlineData(0, false, "Clear sky", "clear-night")]
    [InlineData(2, false, "Partly cloudy", "partly-cloudy-night")]
    [InlineData(65, true, "Heavy rain", "rain-heavy")]
    [InlineData(95, true, "Thunderstorm", "thunderstorm")]
    public void Describe_KnownCodes(int code, bool isDay, string description, string icon) =>
        Assert.Equal((description, icon), WeatherCodeMapper.Describe(code, isDay));

    [Fact]
    public void Describe_UnknownCode_FallsBack() =>
        Assert.Equal(("Unknown", "unknown"), WeatherCodeMapper.Describe(-1));
}
