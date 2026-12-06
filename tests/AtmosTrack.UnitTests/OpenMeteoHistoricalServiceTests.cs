using System.Net;
using AtmosTrack.Core.Common;
using AtmosTrack.Core.Dtos;
using AtmosTrack.Core.Interfaces;
using AtmosTrack.Infrastructure.Caching;
using AtmosTrack.Infrastructure.OpenMeteo;
using AtmosTrack.UnitTests.Fixtures;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AtmosTrack.UnitTests;

public class OpenMeteoHistoricalServiceTests
{
    private static OpenMeteoHistoricalService Create(StubHttpHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://archive.test/") }, NullLogger<OpenMeteoHistoricalService>.Instance);

    private static readonly DateOnly From = new(2026, 1, 1);
    private static readonly DateOnly To = new(2026, 1, 3);

    private const string Json = """
        {"daily":{"time":["2026-01-01","2026-01-02","2026-01-03"],
                  "temperature_2m_max":[5.5,6.0,null],"temperature_2m_min":[1.0,2.0,null],"temperature_2m_mean":[3.2,4.0,null],
                  "precipitation_sum":[0.0,4.2,null],"wind_speed_10m_max":[20.5,30.0,null]}}
        """;

    [Fact]
    public async Task GetDaily_MapsValuesAndNulls_AndBuildsQuery()
    {
        var handler = StubHttpHandler.Json(Json);
        var result = await Create(handler).GetDailyAsync(51.5, -0.12, From, To);

        Assert.True(result.IsSuccess);
        var days = result.Value!;
        Assert.Equal(3, days.Count);
        Assert.Equal(new DateOnly(2026, 1, 2), days[1].Date);
        Assert.Equal(4.2, days[1].PrecipitationSumMm);
        Assert.Equal(3.2, days[0].TemperatureMeanC);
        Assert.Null(days[2].TemperatureMaxC); // unpublished recent day stays null
        var query = handler.Requests.Single().Query;
        Assert.Contains("start_date=2026-01-01", query);
        Assert.Contains("end_date=2026-01-03", query);
        Assert.Contains("latitude=51.5&longitude=-0.12", query);
    }

    [Fact]
    public async Task GetDaily_EndBeforeStart_IsValidationError()
    {
        var result = await Create(StubHttpHandler.Json(Json)).GetDailyAsync(0, 0, To, From);
        Assert.Equal(ErrorKind.Validation, result.Error!.Kind);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task GetDaily_HttpFailure_IsExternalUnavailable(HttpStatusCode status)
    {
        var result = await Create(StubHttpHandler.Json("{}", status)).GetDailyAsync(0, 0, From, To);
        Assert.Equal(ErrorKind.ExternalUnavailable, result.Error!.Kind);
    }

    [Fact]
    public async Task GetDaily_MissingDailyBlock_IsExternalUnavailable()
    {
        var result = await Create(StubHttpHandler.Json("{}")).GetDailyAsync(0, 0, From, To);
        Assert.Equal(ErrorKind.ExternalUnavailable, result.Error!.Kind);
    }

    [Fact]
    public async Task GetDaily_SkipsUnparseableDates()
    {
        var result = await Create(StubHttpHandler.Json("""{"daily":{"time":["garbage","2026-01-02"],"temperature_2m_max":[1,2]}}""")).GetDailyAsync(0, 0, From, To);
        Assert.Equal(new DateOnly(2026, 1, 2), Assert.Single(result.Value!).Date);
    }

    private sealed class CountingHistorical(bool ok = true) : IHistoricalWeatherService
    {
        public int Calls { get; private set; }
        public Task<Result<IReadOnlyList<HistoricalDailyDto>>> GetDailyAsync(double latitude, double longitude, DateOnly from, DateOnly to, CancellationToken ct = default)
        {
            Calls++;
            return Task.FromResult(ok
                ? Result<IReadOnlyList<HistoricalDailyDto>>.Ok([])
                : Result<IReadOnlyList<HistoricalDailyDto>>.Fail(ErrorKind.ExternalUnavailable, "down"));
        }
    }

    private static CachedHistoricalWeatherService Cached(CountingHistorical inner) =>
        new(inner, new MemoryCache(new MemoryCacheOptions()), Options.Create(new OpenMeteoOptions()));

    [Fact]
    public async Task Cache_SameQuery_HitsUpstreamOnce_DifferentRange_Twice()
    {
        var inner = new CountingHistorical();
        var cached = Cached(inner);

        await cached.GetDailyAsync(51.5, -0.12, From, To);
        await cached.GetDailyAsync(51.5, -0.12, From, To);
        await cached.GetDailyAsync(51.5, -0.12, From, To.AddDays(1));

        Assert.Equal(2, inner.Calls);
    }

    [Fact]
    public async Task Cache_DoesNotCacheFailures()
    {
        var inner = new CountingHistorical(ok: false);
        var cached = Cached(inner);

        await cached.GetDailyAsync(1, 1, From, To);
        await cached.GetDailyAsync(1, 1, From, To);

        Assert.Equal(2, inner.Calls);
    }
}
