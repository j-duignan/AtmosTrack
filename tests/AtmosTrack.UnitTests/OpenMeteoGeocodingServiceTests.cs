using System.Net;
using AtmosTrack.Core.Common;
using AtmosTrack.Infrastructure.OpenMeteo;
using AtmosTrack.UnitTests.Fixtures;
using Microsoft.Extensions.Logging.Abstractions;

namespace AtmosTrack.UnitTests;

public class OpenMeteoGeocodingServiceTests
{
    private static OpenMeteoGeocodingService Create(StubHttpHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://geo.test/") }, NullLogger<OpenMeteoGeocodingService>.Instance);

    [Fact]
    public async Task Search_MapsResults_AndEscapesQuery()
    {
        var handler = StubHttpHandler.Json("""
            {"results":[{"id":1,"name":"São Paulo","latitude":-23.5,"longitude":-46.6,"country":"Brazil","country_code":"BR","admin1":"São Paulo","timezone":"America/Sao_Paulo","population":12000000}]}
            """);

        var result = await Create(handler).SearchAsync("São Paulo", 5);

        Assert.True(result.IsSuccess);
        var location = Assert.Single(result.Value!);
        Assert.Equal("BR", location.CountryCode);
        Assert.Equal(-23.5, location.Latitude);
        var query = handler.Requests.Single().Query;
        Assert.Contains("name=S%C3%A3o%20Paulo", query);
        Assert.Contains("count=5", query);
    }

    [Fact]
    public async Task Search_NoMatches_ReturnsEmptySuccess()
    {
        var result = await Create(StubHttpHandler.Json("{\"generationtime_ms\":0.5}")).SearchAsync("zzzz", 5);
        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value!);
    }

    [Fact]
    public async Task Search_BlankQuery_IsValidationError()
    {
        var result = await Create(StubHttpHandler.Json("{}")).SearchAsync("  ", 5);
        Assert.Equal(ErrorKind.Validation, result.Error!.Kind);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    public async Task Search_HttpFailure_IsExternalUnavailable(HttpStatusCode status)
    {
        var result = await Create(StubHttpHandler.Json("{}", status)).SearchAsync("London", 5);
        Assert.Equal(ErrorKind.ExternalUnavailable, result.Error!.Kind);
    }

    [Fact]
    public async Task Search_MalformedJson_IsExternalUnavailable()
    {
        var result = await Create(StubHttpHandler.Json("<html>oops</html>")).SearchAsync("London", 5);
        Assert.Equal(ErrorKind.ExternalUnavailable, result.Error!.Kind);
    }

    [Fact]
    public async Task Search_Timeout_IsExternalUnavailable()
    {
        var result = await Create(StubHttpHandler.Throwing(new TaskCanceledException("timeout"))).SearchAsync("London", 5);
        Assert.Equal(ErrorKind.ExternalUnavailable, result.Error!.Kind);
    }
}
