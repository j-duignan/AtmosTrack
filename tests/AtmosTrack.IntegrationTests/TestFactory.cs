using System.Text.RegularExpressions;
using AtmosTrack.Core.Common;
using AtmosTrack.Core.Dtos;
using AtmosTrack.Core.Interfaces;
using AtmosTrack.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace AtmosTrack.IntegrationTests;

public sealed class FakeWeather : IWeatherService
{
    public bool Fail { get; set; }
    /// <summary>Daily points returned by the forecast; tests set these to provoke alerts.</summary>
    public IReadOnlyList<DailyForecastPointDto> Daily { get; set; } = [];

    public Task<Result<CurrentWeatherDto>> GetCurrentAsync(double latitude, double longitude, CancellationToken ct = default) =>
        Task.FromResult(Fail
            ? Result<CurrentWeatherDto>.Fail(ErrorKind.ExternalUnavailable, "down")
            : Result<CurrentWeatherDto>.Ok(new CurrentWeatherDto(latitude, longitude, "UTC", 0,
                new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero),
                12.5, null, 60, 1013, 10, 180, null, 0, 20, true, 1, "Mainly clear", "clear-day")));

    public Task<Result<ForecastDto>> GetForecastAsync(double latitude, double longitude, CancellationToken ct = default)
    {
        if (Fail) return Task.FromResult(Result<ForecastDto>.Fail(ErrorKind.ExternalUnavailable, "down"));
        var start = new DateTimeOffset(2026, 12, 6, 13, 0, 0, TimeSpan.Zero);
        var hourly = Enumerable.Range(0, 3)
            .Select(i => new HourlyForecastPointDto(start.AddHours(i), 10 + i, 50, 10, 0, 5, 1010, 1, "Mainly clear", "clear-day"))
            .ToList();
        return Task.FromResult(Result<ForecastDto>.Ok(new ForecastDto(latitude, longitude, "UTC", 0,
            new DateTimeOffset(2026, 12, 6, 12, 30, 0, TimeSpan.Zero), hourly, Daily)));
    }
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

public sealed class FakeHistorical : IHistoricalWeatherService
{
    public bool Fail { get; set; }
    public (DateOnly From, DateOnly To)? LastRange { get; private set; }

    public Task<Result<IReadOnlyList<HistoricalDailyDto>>> GetDailyAsync(double latitude, double longitude, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        LastRange = (from, to);
        if (Fail) return Task.FromResult(Result<IReadOnlyList<HistoricalDailyDto>>.Fail(ErrorKind.ExternalUnavailable, "down"));
        IReadOnlyList<HistoricalDailyDto> days = Enumerable.Range(0, to.DayNumber - from.DayNumber + 1)
            .Select(i => new HistoricalDailyDto(from.AddDays(i), 20, 10, 15, i % 2 == 0 ? 0 : 5, 12))
            .ToList();
        return Task.FromResult(Result<IReadOnlyList<HistoricalDailyDto>>.Ok(days));
    }
}

/// <summary>Hosts the real app with an in-memory SQLite database and fake weather providers.</summary>
public sealed class TestFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public FakeWeather Weather { get; } = new();
    public FakeHistorical Historical { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(o => o.UseSqlite(_connection));

            services.RemoveAll<IWeatherService>();
            services.RemoveAll<IGeocodingService>();
            services.RemoveAll<IHistoricalWeatherService>();
            services.AddSingleton<IHistoricalWeatherService>(Historical);
            services.AddSingleton<IWeatherService>(Weather);
            services.AddSingleton<IGeocodingService>(new FakeGeocoding());
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
        return host;
    }

    public HttpClient CreateNoRedirectClient() =>
        CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    /// <summary>Creates a user directly, then signs in through the real login page. Returns a client holding the auth cookie.</summary>
    public async Task<HttpClient> CreateSignedInClientAsync(string email, string password = "Passw0rd!x")
    {
        using (var scope = Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var created = await users.CreateAsync(new ApplicationUser { UserName = email, Email = email }, password);
            Assert.True(created.Succeeded, string.Join(", ", created.Errors.Select(e => e.Description)));
        }

        var client = CreateNoRedirectClient();
        var loginPage = await client.GetStringAsync("/Identity/Account/Login");
        var response = await client.PostAsync("/Identity/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Email"] = email,
            ["Input.Password"] = password,
            ["__RequestVerificationToken"] = ExtractFormToken(loginPage)
        }));
        Assert.Equal(System.Net.HttpStatusCode.Redirect, response.StatusCode);
        return client;
    }

    /// <summary>Reads the API CSRF token the layout exposes, for the client's current identity.</summary>
    public static async Task<string> GetCsrfTokenAsync(HttpClient client)
    {
        var html = await client.GetStringAsync("/");
        var match = Regex.Match(html, "<meta name=\"csrf-token\" content=\"([^\"]+)\"");
        Assert.True(match.Success, "csrf meta tag not found");
        return System.Net.WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    private static string ExtractFormToken(string html)
    {
        var match = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.True(match.Success, "antiforgery form token not found");
        return System.Net.WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _connection.Dispose();
    }
}
