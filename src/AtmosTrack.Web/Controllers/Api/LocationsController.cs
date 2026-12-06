using AtmosTrack.Core.Dtos;
using AtmosTrack.Core.Interfaces;
using AtmosTrack.Web.Models.Api;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtmosTrack.Web.Controllers.Api;

[ApiController]
[Route("api/locations")]
[Produces("application/json")]
public sealed class LocationsController(IGeocodingService geocoding) : ControllerBase
{
    /// <summary>Searches worldwide locations by name. Returns an empty list when nothing matches.</summary>
    [HttpGet("search")]
    [EnableRateLimiting("search")]
    [ProducesResponseType<IReadOnlyList<GeoLocationDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<IReadOnlyList<GeoLocationDto>>> Search([FromQuery] LocationSearchRequest request, CancellationToken ct) =>
        this.ToActionResult(await geocoding.SearchAsync(request.Q, request.Count, ct));
}
