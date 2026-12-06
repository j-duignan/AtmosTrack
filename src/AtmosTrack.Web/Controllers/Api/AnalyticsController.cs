using AtmosTrack.Core.Analytics;
using AtmosTrack.Core.Dtos;
using AtmosTrack.Core.Interfaces;
using AtmosTrack.Web.Models.Api;
using Microsoft.AspNetCore.Mvc;

namespace AtmosTrack.Web.Controllers.Api;

/// <summary>Statistics computed over the Historical Weather API for the last <c>days</c> days up to yesterday.</summary>
[ApiController]
[Route("api/analytics")]
[Produces("application/json")]
public sealed class AnalyticsController(IHistoricalWeatherService historical, TimeProvider clock) : ControllerBase
{
    [HttpGet("temperature")]
    [ProducesResponseType<TemperatureAnalyticsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<TemperatureAnalyticsDto>> Temperature([FromQuery] AnalyticsRequest request, CancellationToken ct)
    {
        var (from, to) = Range(request.Days);
        var result = await historical.GetDailyAsync(request.Lat!.Value, request.Lon!.Value, from, to, ct);
        if (!result.IsSuccess) return this.ToActionResult(result).Result!;
        return Ok(AnalyticsCalculator.Temperature(result.Value!, from, to));
    }

    [HttpGet("rainfall")]
    [ProducesResponseType<RainfallAnalyticsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<RainfallAnalyticsDto>> Rainfall([FromQuery] AnalyticsRequest request, CancellationToken ct)
    {
        var (from, to) = Range(request.Days);
        var result = await historical.GetDailyAsync(request.Lat!.Value, request.Lon!.Value, from, to, ct);
        if (!result.IsSuccess) return this.ToActionResult(result).Result!;
        return Ok(AnalyticsCalculator.Rainfall(result.Value!, from, to));
    }

    private (DateOnly From, DateOnly To) Range(int days)
    {
        var to = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime).AddDays(-1);
        return (to.AddDays(-(days - 1)), to);
    }
}
