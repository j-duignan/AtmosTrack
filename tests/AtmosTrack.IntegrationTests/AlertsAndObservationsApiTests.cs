using System.Net;
using System.Net.Http.Json;
using AtmosTrack.Core.Dtos;

namespace AtmosTrack.IntegrationTests;

public class AlertsAndObservationsApiTests(TestFactory factory) : IClassFixture<TestFactory>
{
    private static async Task<SavedLocationDto> SaveAsync(HttpClient client, string csrf, string name, double lat, double lon)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/locations") { Content = JsonContent.Create(new { name, latitude = lat, longitude = lon }) };
        request.Headers.Add("X-CSRF-TOKEN", csrf);
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<SavedLocationDto>())!;
    }

    private async Task<(HttpClient Client, string Csrf)> NewUserAsync()
    {
        var client = await factory.CreateSignedInClientAsync($"{Guid.NewGuid():N}@example.com");
        return (client, await TestFactory.GetCsrfTokenAsync(client));
    }

    private static DailyForecastPointDto HotTomorrow() =>
        new(DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1), 38, 22, 0, 0, 10, 8, null, null, 0, "", "");

    [Fact]
    public async Task Alerts_Anonymous_Returns401() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateNoRedirectClient().GetAsync("/api/alerts")).StatusCode);

    [Fact]
    public async Task Alerts_NoAlertingWeather_ReturnsEmptyList()
    {
        factory.Weather.Daily = [];
        var (client, csrf) = await NewUserAsync();
        await SaveAsync(client, csrf, "Calm", 10, 10);

        Assert.Empty((await client.GetFromJsonAsync<List<AlertDto>>("/api/alerts"))!);
    }

    [Fact]
    public async Task SavingLocation_WithHotForecast_CreatesAlert_VisibleOnlyToOwner()
    {
        factory.Weather.Daily = [HotTomorrow()];
        try
        {
            var (alice, aliceCsrf) = await NewUserAsync();
            var (bob, _) = await NewUserAsync();
            var location = await SaveAsync(alice, aliceCsrf, "Madrid", 40.4, -3.7);

            var aliceAlerts = await alice.GetFromJsonAsync<List<AlertDto>>("/api/alerts");
            var alert = Assert.Single(aliceAlerts!);
            Assert.Equal("HighTemperature", alert.Type);
            Assert.Equal("Warning", alert.Severity);
            Assert.Equal(location.Id, alert.LocationId);
            Assert.Equal("Madrid", alert.LocationName);
            Assert.Equal(DateTimeKind.Utc, alert.StartsUtc.Kind);

            Assert.Empty((await bob.GetFromJsonAsync<List<AlertDto>>("/api/alerts"))!);
            Assert.Single((await alice.GetFromJsonAsync<List<AlertDto>>($"/api/alerts?locationId={location.Id}"))!);
            Assert.Empty((await alice.GetFromJsonAsync<List<AlertDto>>($"/api/alerts?locationId={location.Id + 999}"))!);
        }
        finally { factory.Weather.Daily = []; }
    }

    [Fact]
    public async Task Observations_ReturnTrackedData_ForOwner()
    {
        var (client, csrf) = await NewUserAsync();
        var location = await SaveAsync(client, csrf, "Lima", -12.0, -77.0);

        var rows = await client.GetFromJsonAsync<List<ObservationDto>>($"/api/locations/{location.Id}/observations?from=2026-12-01T00:00:00Z&to=2026-12-31T00:00:00Z");

        var row = Assert.Single(rows!);
        Assert.Equal(12.5, row.TemperatureC);
        Assert.Equal(new DateTime(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc), row.ObservedAtUtc);
    }

    [Fact]
    public async Task Observations_OutsideWindow_AreExcluded()
    {
        var (client, csrf) = await NewUserAsync();
        var location = await SaveAsync(client, csrf, "Quito", -0.2, -78.5);

        var rows = await client.GetFromJsonAsync<List<ObservationDto>>($"/api/locations/{location.Id}/observations?from=2026-01-01T00:00:00Z&to=2026-01-02T00:00:00Z");
        Assert.Empty(rows!);
    }

    [Fact]
    public async Task Observations_OfAnotherUsersLocation_Returns404()
    {
        var (alice, aliceCsrf) = await NewUserAsync();
        var (bob, _) = await NewUserAsync();
        var location = await SaveAsync(alice, aliceCsrf, "Bern", 46.9, 7.4);

        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync($"/api/locations/{location.Id}/observations")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await alice.GetAsync($"/api/locations/{location.Id + 999}/observations")).StatusCode);
    }

    [Fact]
    public async Task Observations_Anonymous_Returns401() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateNoRedirectClient().GetAsync("/api/locations/1/observations")).StatusCode);

    [Theory]
    [InlineData("from=2026-12-10T00:00:00Z&to=2026-12-01T00:00:00Z")]
    [InlineData("from=2026-01-01T00:00:00Z&to=2026-12-01T00:00:00Z")]
    public async Task Observations_InvalidWindow_Returns400(string query)
    {
        var (client, csrf) = await NewUserAsync();
        var location = await SaveAsync(client, csrf, "Oslo", 59.9, 10.7);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/locations/{location.Id}/observations?{query}")).StatusCode);
    }
}
