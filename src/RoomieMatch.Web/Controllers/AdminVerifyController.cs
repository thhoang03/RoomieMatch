using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RoomieMatch.Application.Listings;

namespace RoomieMatch.Web.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/v1/admin/rooms")]
[Produces("application/json")]
public sealed class AdminVerifyController : ControllerBase
{
    private readonly IAdminVerifyService _adminVerifyService;

    public AdminVerifyController(IAdminVerifyService adminVerifyService)
    {
        _adminVerifyService = adminVerifyService;
    }

    /// <summary>Lists rooms awaiting field verification for the Blue Tick badge (60.000 VND).</summary>
    [HttpGet("pending-verification")]
    [ProducesResponseType(typeof(IReadOnlyList<AdminVerificationRoomDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<AdminVerificationRoomDto>>> GetPendingVerification(
        CancellationToken cancellationToken) =>
        Ok(await _adminVerifyService.GetPendingVerificationRoomsAsync(cancellationToken));

    /// <summary>Grants Blue Tick verification and records the preliminary safety inspection timestamp.</summary>
    [HttpPost("{id:guid}/verify-blue-tick")]
    [ProducesResponseType(typeof(RoomDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoomDetailDto>> VerifyBlueTick(
        Guid id,
        CancellationToken cancellationToken) =>
        Ok(await _adminVerifyService.VerifyBlueTickAsync(id, cancellationToken));

    /// <summary>Activates VIP listing boost for 30 days (80.000 VND standard package).</summary>
    [HttpPost("{id:guid}/activate-vip")]
    [ProducesResponseType(typeof(RoomDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoomDetailDto>> ActivateVip(
        Guid id,
        [FromBody] ActivateVipRequest? request,
        CancellationToken cancellationToken) =>
        Ok(await _adminVerifyService.ActivateVipAsync(id, request ?? new ActivateVipRequest(), cancellationToken));
}
