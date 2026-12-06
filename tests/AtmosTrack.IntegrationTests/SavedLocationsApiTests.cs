using System.Net;
using System.Net.Http.Json;
using AtmosTrack.Core.Dtos;
using AtmosTrack.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AtmosTrack.IntegrationTests;

public class SavedLocationsApiTests(TestFactory factory) : IClassFixture<TestFactory>
{
    private static object Place(string name = "Paris", double lat = 48.8566, double lon = 2.3522) =>
        new { name, country = "France", region = "Île-de-France", latitude = lat, longitude = lon, timezone = "Europe/Paris" };

    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string url, string csrf, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        if (csrf.Length > 0) request.Headers.Add("X-CSRF-TOKEN", csrf);
        if (body is not null) request.Content = JsonContent.Create(body);
        return await client.SendAsync(request);
    }

    private async Task<(HttpClient Client, string Csrf)> NewUserAsync()
    {
        var client = await factory.CreateSignedInClientAsync($"{Guid.NewGuid():N}@example.com");
        return (client, await TestFactory.GetCsrfTokenAsync(client));
    }

    [Fact]
    public async Task Anonymous_GetsUnauthorized_NotARedirect()
    {
        var response = await factory.CreateNoRedirectClient().GetAsync("/api/locations");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithoutCsrfToken_IsRejected()
    {
        var (client, _) = await NewUserAsync();
        var response = await SendAsync(client, HttpMethod.Post, "/api/locations", "", Place());
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty((await client.GetFromJsonAsync<List<SavedLocationDto>>("/api/locations"))!);
    }

    [Fact]
    public async Task Create_ListAndDelete_RoundTrip()
    {
        var (client, csrf) = await NewUserAsync();

        var created = await SendAsync(client, HttpMethod.Post, "/api/locations", csrf, Place());
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var dto = (await created.Content.ReadFromJsonAsync<SavedLocationDto>())!;
        Assert.Equal("Paris", dto.Name);
        Assert.Equal(DateTimeKind.Utc, dto.CreatedUtc.Kind);

        var list = await client.GetFromJsonAsync<List<SavedLocationDto>>("/api/locations");
        Assert.Equal(dto.Id, Assert.Single(list!).Id);

        var deleted = await SendAsync(client, HttpMethod.Delete, $"/api/locations/{dto.Id}", csrf);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Empty((await client.GetFromJsonAsync<List<SavedLocationDto>>("/api/locations"))!);
    }

    [Fact]
    public async Task Create_StoresInitialObservationAndForecast()
    {
        var (client, csrf) = await NewUserAsync();
        var created = await SendAsync(client, HttpMethod.Post, "/api/locations", csrf, Place("Rome", 41.9, 12.5));
        var id = (await created.Content.ReadFromJsonAsync<SavedLocationDto>())!.Id;

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(1, await db.WeatherObservations.CountAsync(o => o.LocationId == id));
        Assert.Equal(3, await db.WeatherForecasts.CountAsync(f => f.LocationId == id));
    }

    [Fact]
    public async Task Create_SamePlaceTwice_Returns409()
    {
        var (client, csrf) = await NewUserAsync();
        await SendAsync(client, HttpMethod.Post, "/api/locations", csrf, Place());
        var second = await SendAsync(client, HttpMethod.Post, "/api/locations", csrf, Place());
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Theory]
    [InlineData("", 10, 10)]
    [InlineData("X", 91, 10)]
    [InlineData("X", 10, -181)]
    public async Task Create_InvalidBody_Returns400(string name, double lat, double lon)
    {
        var (client, csrf) = await NewUserAsync();
        var response = await SendAsync(client, HttpMethod.Post, "/api/locations", csrf, Place(name, lat, lon));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_MissingCoordinates_Returns400()
    {
        var (client, csrf) = await NewUserAsync();
        var response = await SendAsync(client, HttpMethod.Post, "/api/locations", csrf, new { name = "Nowhere" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UsersCannotSeeOrDeleteEachOthersLocations()
    {
        var (alice, aliceCsrf) = await NewUserAsync();
        var (bob, bobCsrf) = await NewUserAsync();

        var created = await SendAsync(alice, HttpMethod.Post, "/api/locations", aliceCsrf, Place());
        var aliceLocation = (await created.Content.ReadFromJsonAsync<SavedLocationDto>())!;

        Assert.Empty((await bob.GetFromJsonAsync<List<SavedLocationDto>>("/api/locations"))!);

        var bobDelete = await SendAsync(bob, HttpMethod.Delete, $"/api/locations/{aliceLocation.Id}", bobCsrf);
        Assert.Equal(HttpStatusCode.NotFound, bobDelete.StatusCode);

        // Alice's location survived Bob's attempt.
        Assert.Single((await alice.GetFromJsonAsync<List<SavedLocationDto>>("/api/locations"))!);
    }

    [Fact]
    public async Task Delete_UnknownId_Returns404()
    {
        var (client, csrf) = await NewUserAsync();
        var response = await SendAsync(client, HttpMethod.Delete, "/api/locations/999999", csrf);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Create_BeyondLimit_Returns409()
    {
        var (client, csrf) = await NewUserAsync();
        for (var i = 0; i < 20; i++)
            Assert.Equal(HttpStatusCode.Created, (await SendAsync(client, HttpMethod.Post, "/api/locations", csrf, Place($"P{i}", i, i))).StatusCode);

        var overLimit = await SendAsync(client, HttpMethod.Post, "/api/locations", csrf, Place("Extra", 50, 50));
        Assert.Equal(HttpStatusCode.Conflict, overLimit.StatusCode);
    }

    [Fact]
    public async Task Create_WhenWeatherProviderDown_StillSavesLocation()
    {
        var (client, csrf) = await NewUserAsync();
        factory.Weather.Fail = true;
        try
        {
            var response = await SendAsync(client, HttpMethod.Post, "/api/locations", csrf, Place("Oslo", 59.9, 10.7));
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }
        finally { factory.Weather.Fail = false; }
    }
}
