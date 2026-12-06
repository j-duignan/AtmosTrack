using System.Security.Claims;
using AtmosTrack.Core.Dtos;
using AtmosTrack.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AtmosTrack.Web.Controllers.Api;

[ApiController]
[Authorize]
[Route("api/alerts")]
[Produces("application/json")]
public sealed class AlertsController(IAlertRepository alerts, TimeProvider clock) : ControllerBase
{
    /// <summary>Active and upcoming alerts for the signed-in user's saved locations, most severe first.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<AlertDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<AlertDto>>> List([FromQuery] int? locationId, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("Authenticated user has no id claim.");
        return Ok(await alerts.ListActiveForUserAsync(userId, clock.GetUtcNow().UtcDateTime, locationId, ct));
    }
}
