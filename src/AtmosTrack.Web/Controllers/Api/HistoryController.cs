using AtmosTrack.Core.Dtos;
using AtmosTrack.Core.Interfaces;
using AtmosTrack.Web.Models.Api;
using Microsoft.AspNetCore.Mvc;

namespace AtmosTrack.Web.Controllers.Api;

[ApiController]
[Route("api/weather")]
[Produces("application/json")]
public sealed class HistoryController(IHistoricalWeatherService historical, TimeProvider clock) : ControllerBase
{
    private const int MaxSpanDays = 731;
    private static readonly DateOnly EarliestDate = new(1940, 1, 1);

    /// <summary>Daily historical weather for a coordinate. Defaults to the 30 days up to yesterday.</summary>
    [HttpGet("history")]
    [ProducesResponseType<IReadOnlyList<HistoricalDailyDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<IReadOnlyList<HistoricalDailyDto>>> GetHistory([FromQuery] HistoryRequest request, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var to = request.To ?? today.AddDays(-1);
        var from = request.From ?? to.AddDays(-29);

        if (to > today) return Problem(detail: "The end date cannot be in the future.", statusCode: 400, title: "Invalid request");
        if (from > to) return Problem(detail: "The start date must not be after the end date.", statusCode: 400, title: "Invalid request");
        if (from < EarliestDate) return Problem(detail: $"Historical data is only available from {EarliestDate:yyyy-MM-dd}.", statusCode: 400, title: "Invalid request");
        if (to.DayNumber - from.DayNumber + 1 > MaxSpanDays) return Problem(detail: $"The range may span at most {MaxSpanDays} days.", statusCode: 400, title: "Invalid request");

        return this.ToActionResult(await historical.GetDailyAsync(request.Lat!.Value, request.Lon!.Value, from, to, ct));
    }
}
