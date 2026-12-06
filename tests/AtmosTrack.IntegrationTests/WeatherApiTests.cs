using System.Net;
using System.Net.Http.Json;
using AtmosTrack.Core.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace AtmosTrack.IntegrationTests;

public class WeatherApiTests : IClassFixture<TestFactory>
{
    private readonly TestFactory _factory;
    private readonly HttpClient _client;

    public WeatherApiTests(TestFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        _factory.Weather.Fail = false;
    }

    [Fact]
    public async Task Current_ValidCoordinates_ReturnsDto()
    {
        var dto = await _client.GetFromJsonAsync<CurrentWeatherDto>("/api/weather/current?lat=51.5&lon=-0.12");
        Assert.Equal(12.5, dto!.TemperatureC);
        Assert.Equal(51.5, dto.Latitude);
    }

    [Theory]
    [InlineData("/api/weather/current")]
    [InlineData("/api/weather/current?lat=91&lon=0")]
    [InlineData("/api/weather/current?lat=0&lon=-181")]
    [InlineData("/api/weather/forecast?lat=abc&lon=0")]
    [InlineData("/api/locations/search")]
    [InlineData("/api/locations/search?q=a")]
    [InlineData("/api/locations/search?q=London&count=500")]
    public async Task InvalidRequests_Return400(string url)
    {
        var response = await _client.GetAsync(url);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Forecast_ValidCoordinates_ReturnsOk()
    {
        var response = await _client.GetAsync("/api/weather/forecast?lat=1&lon=2");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task UpstreamFailure_Returns503ProblemDetails()
    {
        _factory.Weather.Fail = true;
        var response = await _client.GetAsync("/api/weather/current?lat=1&lon=2");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(503, problem!.Status);
    }

    [Fact]
    public async Task Search_ReturnsMatches_AndEmptyListWhenNone()
    {
        var found = await _client.GetFromJsonAsync<List<GeoLocationDto>>("/api/locations/search?q=Paris");
        Assert.Equal("Paris", Assert.Single(found!).Name);

        var none = await _client.GetFromJsonAsync<List<GeoLocationDto>>("/api/locations/search?q=nowhere");
        Assert.Empty(none!);
    }
}
