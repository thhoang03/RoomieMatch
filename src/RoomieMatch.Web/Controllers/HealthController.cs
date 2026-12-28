using Microsoft.AspNetCore.Mvc;

namespace RoomieMatch.Web.Controllers;

[ApiController]
[Route("api/v1/health")]
public sealed class HealthController : ControllerBase
{
    /// <summary>
    /// Returns basic service liveness status for local development and CI smoke checks.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Get() => Ok(new
    {
        service = "RoomieMatch Hòa Lạc API",
        version = "v1",
        status = "healthy",
        timestampUtc = DateTimeOffset.UtcNow
    });
}
