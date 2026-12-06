using System.Security.Claims;
using AtmosTrack.Core.Dtos;
using AtmosTrack.Core.Interfaces;
using AtmosTrack.Core.Services;
using AtmosTrack.Web.Models.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AtmosTrack.Web.Controllers.Api;

/// <summary>The signed-in user's saved locations. Every operation is scoped to the caller's own id.</summary>
[ApiController]
[Authorize]
[Route("api/locations")]
[Produces("application/json")]
public sealed class SavedLocationsController(
    ILocationRepository locations,
    IWeatherCollectionService collector,
    ILogger<SavedLocationsController> logger) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Authenticated user has no id claim.");

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<SavedLocationDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<SavedLocationDto>>> List(CancellationToken ct) =>
        Ok(await locations.ListForUserAsync(UserId, ct));

    [HttpPost]
    [AutoValidateAntiforgeryToken]
    [ProducesResponseType<SavedLocationDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SavedLocationDto>> Create([FromBody] SaveLocationRequest request, CancellationToken ct)
    {
        var result = await locations.AddAsync(UserId, new SaveLocationCommand(
            request.Name, request.Country, request.Region, request.Latitude!.Value, request.Longitude!.Value, request.Timezone), ct);
        if (!result.IsSuccess) return this.ToActionResult(result);

        // Best effort: capture a first observation and forecast so history starts immediately.
        try { await collector.CollectAsync(result.Value!.Id, ct); }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Initial weather collection failed for new location {LocationId}", result.Value!.Id);
        }

        return CreatedAtAction(nameof(List), new { }, result.Value);
    }

    [HttpDelete("{id:int}")]
    [AutoValidateAntiforgeryToken]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var result = await locations.DeleteAsync(UserId, id, ct);
        return result.IsSuccess ? NoContent() : this.ToActionResult(result).Result!;
    }
}
