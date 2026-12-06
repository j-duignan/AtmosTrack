namespace AtmosTrack.IntegrationTests;

public class PageTests(TestFactory factory) : IClassFixture<TestFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Theory]
    [InlineData("/", "Dashboard")]
    [InlineData("/Home/Forecast", "Forecast")]
    [InlineData("/Home/History", "History")]
    [InlineData("/Home/Analytics", "Analytics")]
    [InlineData("/Home/Monitor", "Monitor")]
    [InlineData("/Home/Map", "Map")]
    public async Task Page_RendersWithNavigationAndTitle(string url, string title)
    {
        var html = await _client.GetStringAsync(url);
        Assert.Contains($"<title>{title} · AtmosTrack</title>", html);
        Assert.Contains("id=\"location-search\"", html);
        Assert.Contains("/Home/Forecast", html);
    }

    [Theory]
    [InlineData("/Identity/Account/Login")]
    [InlineData("/Identity/Account/Register")]
    public async Task IdentityPages_Render(string url)
    {
        var response = await _client.GetAsync(url);
        response.EnsureSuccessStatusCode();
    }

    [Theory]
    [InlineData("/js/atmos.js")]
    [InlineData("/js/dashboard.js")]
    [InlineData("/js/forecast.js")]
    [InlineData("/js/history.js")]
    [InlineData("/js/analytics.js")]
    [InlineData("/js/monitor.js")]
    [InlineData("/js/map.js")]
    [InlineData("/lib/leaflet/leaflet.js")]
    [InlineData("/lib/leaflet/leaflet.css")]
    [InlineData("/lib/leaflet/images/marker-icon.png")]
    [InlineData("/lib/chartjs/chart.umd.js")]
    [InlineData("/css/site.css")]
    public async Task StaticAssets_AreServed(string url)
    {
        var response = await _client.GetAsync(url);
        response.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task AnonymousUser_SeesSignInPrompt_NotSavedList()
    {
        var html = await _client.GetStringAsync("/");
        Assert.Contains("Sign in", html);
        Assert.DoesNotContain("id=\"saved-list\"", html);
    }

    [Fact]
    public async Task MapPage_LoadsLeafletFromLocalAssets_NotACdn()
    {
        var html = await _client.GetStringAsync("/Home/Map");
        Assert.Contains("/lib/leaflet/leaflet.js", html);
        Assert.Contains("/lib/leaflet/leaflet.css", html);
        Assert.DoesNotContain("unpkg.com", html);
    }

    [Fact]
    public async Task MonitorPage_Anonymous_PromptsForSignIn_AndDoesNotLoadMonitorScript()
    {
        var html = await _client.GetStringAsync("/Home/Monitor");
        Assert.Contains("Sign in to monitor", html);
        Assert.DoesNotContain("monitor.js", html);
    }

    [Fact]
    public async Task MonitorPage_SignedIn_ShowsAlertsAndLocationsSections()
    {
        var client = await factory.CreateSignedInClientAsync($"{Guid.NewGuid():N}@example.com");
        var html = await client.GetStringAsync("/Home/Monitor");
        Assert.Contains("id=\"alerts-list\"", html);
        Assert.Contains("id=\"monitor-grid\"", html);
        Assert.Contains("monitor.js", html);
    }
}
