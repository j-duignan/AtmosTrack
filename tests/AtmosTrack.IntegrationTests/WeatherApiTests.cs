using System.Net;
using System.Net.Http.Json;
using AtmosTrack.Core.Common;
using AtmosTrack.Core.Dtos;
using AtmosTrack.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace AtmosTrack.IntegrationTests;

public class WeatherApiTests : IClassFixture<WeatherApiTests.Factory>
{
    public sealed class FakeWeather : IWeatherService
    {
        public bool Fail { get; set; }

        public Task<Result<CurrentWeatherDto>> GetCurrentAsync(double latitude, double longitude, CancellationToken ct = default) =>
            Task.FromResult(Fail
                ? Result<CurrentWeatherDto>.Fail(ErrorKind.ExternalUnavailable, "down")
                : Result<CurrentWeatherDto>.Ok(new CurrentWeatherDto(latitude, longitude, "UTC", 0, DateTimeOffset.UnixEpoch,
                    12.5, null, 60, 1013, 10, 180, null, 0, 20, true, 1, "Mainly clear", "clear-day")));

        public Task<Result<ForecastDto>> GetForecastAsync(double latitude, double longitude, CancellationToken ct = default) =>
            Task.FromResult(Result<ForecastDto>.Ok(new ForecastDto(latitude, longitude, "UTC", 0, DateTimeOffset.UnixEpoch, [], [])));
    }

    public sealed class FakeGeocoding : IGeocodingService
    {
        public Task<Result<IReadOnlyList<GeoLocationDto>>> SearchAsync(string query, int maxResults, CancellationToken ct = default)
        {
            IReadOnlyList<GeoLocationDto> list = query == "nowhere"
                ? []
                : [new GeoLocationDto(1, query, 10, 20, "Testland", "TL", null, "UTC", null, null)];
            return Task.FromResult(Result<IReadOnlyList<GeoLocationDto>>.Ok(list));
        }
    }

    public sealed class Factory : WebApplicationFactory<Program>
    {
        public FakeWeather Weather { get; } = new();

        protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder) =>
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<IWeatherService>(Weather);
                services.AddSingleton<IGeocodingService>(new FakeGeocoding());
            });
    }

    private readonly Factory _factory;
    private readonly HttpClient _client;

    public WeatherApiTests(Factory factory)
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
