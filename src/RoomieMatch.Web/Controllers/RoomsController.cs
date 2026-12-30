using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RoomieMatch.Application.Listings;

namespace RoomieMatch.Web.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/v1/rooms")]
[Produces("application/json")]
public sealed class RoomsController : ControllerBase
{
    private readonly IRoomCatalogService _catalogService;

    public RoomsController(IRoomCatalogService catalogService)
    {
        _catalogService = catalogService;
    }

    /// <summary>
    /// Searches public vacant rooms sorted by active VIP boost, Blue Tick verification, and latest update.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<RoomListItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<RoomListItemDto>>> SearchRooms(
        [FromQuery] RoomSearchQuery query,
        CancellationToken cancellationToken) =>
        Ok(await _catalogService.SearchPublicRoomsAsync(query, cancellationToken));

    /// <summary>
    /// Gets transparent fees, media, and preliminary safety checklist disclaimer for a public vacant room.
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(RoomDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoomDetailDto>> GetRoomDetail(
        Guid id,
        CancellationToken cancellationToken) =>
        Ok(await _catalogService.GetPublicRoomDetailAsync(id, cancellationToken));
}
