using AtmosTrack.Core.Common;
using Microsoft.AspNetCore.Mvc;

namespace AtmosTrack.Web.Controllers.Api;

internal static class ApiControllerExtensions
{
    /// <summary>Maps a <see cref="Result{T}"/> to 200 on success or an RFC 7807 problem response on failure.</summary>
    public static ActionResult<T> ToActionResult<T>(this ControllerBase controller, Result<T> result)
    {
        if (result.IsSuccess) return controller.Ok(result.Value);

        var error = result.Error!;
        var (status, title) = error.Kind switch
        {
            ErrorKind.Validation => (StatusCodes.Status400BadRequest, "Invalid request"),
            ErrorKind.NotFound => (StatusCodes.Status404NotFound, "Not found"),
            ErrorKind.Conflict => (StatusCodes.Status409Conflict, "Conflict"),
            _ => (StatusCodes.Status503ServiceUnavailable, "Upstream service unavailable")
        };
        return controller.Problem(detail: error.Message, statusCode: status, title: title);
    }
}
