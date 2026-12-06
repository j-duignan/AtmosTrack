using AtmosTrack.Core.Dtos;
using AtmosTrack.Core.Interfaces;
using AtmosTrack.Web.Models.Api;
using Microsoft.AspNetCore.Mvc;

namespace AtmosTrack.Web.Controllers.Api;

[ApiController]
[Route("api/weather")]
[Produces("application/json")]
public sealed class WeatherController(IWeatherService weather) : ControllerBase
{
    /// <summary>Current conditions for a coordinate.</summary>
    [HttpGet("current")]
    [ProducesResponseType<CurrentWeatherDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<CurrentWeatherDto>> GetCurrent([FromQuery] CoordinatesRequest request, CancellationToken ct) =>
        this.ToActionResult(await weather.GetCurrentAsync(request.Lat!.Value, request.Lon!.Value, ct));

    /// <summary>Hourly (48h) and 7-day forecast for a coordinate.</summary>
    [HttpGet("forecast")]
    [ProducesResponseType<ForecastDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ForecastDto>> GetForecast([FromQuery] CoordinatesRequest request, CancellationToken ct) =>
        this.ToActionResult(await weather.GetForecastAsync(request.Lat!.Value, request.Lon!.Value, ct));
}
