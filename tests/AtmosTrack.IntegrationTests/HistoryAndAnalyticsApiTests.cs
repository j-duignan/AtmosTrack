using System.Net;
using System.Net.Http.Json;
using AtmosTrack.Core.Dtos;

namespace AtmosTrack.IntegrationTests;

public class HistoryAndAnalyticsApiTests : IClassFixture<TestFactory>
{
    private readonly TestFactory _factory;
    private readonly HttpClient _client;

    public HistoryAndAnalyticsApiTests(TestFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        factory.Historical.Fail = false;
    }

    private static string Today => DateTime.UtcNow.ToString("yyyy-MM-dd");

    [Fact]
    public async Task History_ExplicitRange_ReturnsDailyRows()
    {
        var days = await _client.GetFromJsonAsync<List<HistoricalDailyDto>>("/api/weather/history?lat=51.5&lon=-0.12&from=2026-01-01&to=2026-01-10");
        Assert.Equal(10, days!.Count);
        Assert.Equal(new DateOnly(2026, 1, 1), days[0].Date);
    }

    [Fact]
    public async Task History_DefaultsToThirtyDaysEndingYesterday()
    {
        await _client.GetAsync("/api/weather/history?lat=1&lon=2");

        var (from, to) = _factory.Historical.LastRange!.Value;
        var yesterday = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1);
        Assert.Equal(yesterday, to);
        Assert.Equal(30, to.DayNumber - from.DayNumber + 1);
    }

    [Theory]
    [InlineData("/api/weather/history")]
    [InlineData("/api/weather/history?lat=95&lon=0")]
    [InlineData("/api/weather/history?lat=1&lon=2&from=2026-02-01&to=2026-01-01")]
    [InlineData("/api/weather/history?lat=1&lon=2&from=1900-01-01&to=1900-02-01")]
    [InlineData("/api/weather/history?lat=1&lon=2&from=2020-01-01&to=2022-12-31")]
    [InlineData("/api/weather/history?lat=1&lon=2&from=not-a-date")]
    public async Task History_InvalidRequests_Return400(string url)
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task History_FutureEndDate_Returns400()
    {
        var future = DateTime.UtcNow.AddDays(5).ToString("yyyy-MM-dd");
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.GetAsync($"/api/weather/history?lat=1&lon=2&from={Today}&to={future}")).StatusCode);
    }

    [Fact]
    public async Task History_UpstreamDown_Returns503()
    {
        _factory.Historical.Fail = true;
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await _client.GetAsync("/api/weather/history?lat=1&lon=2")).StatusCode);
    }

    [Fact]
    public async Task TemperatureAnalytics_ReturnsStatsForRequestedWindow()
    {
        var r = await _client.GetFromJsonAsync<TemperatureAnalyticsDto>("/api/analytics/temperature?lat=51.5&lon=-0.12&days=30");

        Assert.Equal(30, r!.DaysWithData);
        Assert.Equal(15, r.MeanC);
        Assert.Equal(20, r.MeanMaxC);
        Assert.Equal(DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1), r.To);
        Assert.Equal(30, r.To.DayNumber - r.From.DayNumber + 1);
        Assert.NotEmpty(r.Monthly);
    }

    [Fact]
    public async Task RainfallAnalytics_ReturnsStats_AndDefaultsTo90Days()
    {
        var r = await _client.GetFromJsonAsync<RainfallAnalyticsDto>("/api/analytics/rainfall?lat=51.5&lon=-0.12");

        Assert.Equal(90, r!.DaysWithData);
        Assert.Equal(45, r.RainyDays); // fake alternates 0 mm / 5 mm
        Assert.Equal(1, r.LongestDrySpellDays);
    }

    [Theory]
    [InlineData("/api/analytics/temperature?lat=1&lon=2&days=6")]
    [InlineData("/api/analytics/temperature?lat=1&lon=2&days=731")]
    [InlineData("/api/analytics/rainfall?lat=1&lon=2&days=abc")]
    [InlineData("/api/analytics/rainfall")]
    public async Task Analytics_InvalidRequests_Return400(string url)
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task Analytics_UpstreamDown_Returns503()
    {
        _factory.Historical.Fail = true;
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await _client.GetAsync("/api/analytics/temperature?lat=1&lon=2")).StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await _client.GetAsync("/api/analytics/rainfall?lat=1&lon=2")).StatusCode);
    }
}
