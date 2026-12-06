namespace AtmosTrack.IntegrationTests;

public class PageTests(TestFactory factory) : IClassFixture<TestFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Theory]
    [InlineData("/", "Dashboard")]
    [InlineData("/Home/Forecast", "Forecast")]
    [InlineData("/Home/History", "History")]
    [InlineData("/Home/Analytics", "Analytics")]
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
}
