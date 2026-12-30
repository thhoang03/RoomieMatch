using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RoomieMatch.Application.Billing;
using RoomieMatch.Application.Listings;
using RoomieMatch.Domain.Common;
using RoomieMatch.Domain.Listings;

namespace RoomieMatch.Web.Controllers;

[ApiController]
[Authorize(Roles = "Landlord")]
[Route("api/v1/landlord")]
[Produces("application/json")]
public sealed class LandlordRoomsController : ControllerBase
{
    private const long MaxUploadRequestBytes = ListingConstants.MaxVideoSizeBytes + (1024 * 1024);

    private readonly ILandlordListingsService _listingsService;
    private readonly IBillingService _billingService;

    public LandlordRoomsController(
        ILandlordListingsService listingsService,
        IBillingService billingService)
    {
        _listingsService = listingsService;
        _billingService = billingService;
    }

    /// <summary>Lists all boarding houses owned by the authenticated landlord.</summary>
    [HttpGet("boarding-houses")]
    [ProducesResponseType(typeof(IReadOnlyList<BoardingHouseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<BoardingHouseDto>>> GetMyBoardingHouses(
        CancellationToken cancellationToken) =>
        Ok(await _listingsService.GetMyBoardingHousesAsync(cancellationToken));

    /// <summary>Creates a new boarding house with preliminary fire-safety checklist.</summary>
    [HttpPost("boarding-houses")]
    [ProducesResponseType(typeof(BoardingHouseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BoardingHouseDto>> CreateBoardingHouse(
        [FromBody] CreateBoardingHouseRequest request,
        CancellationToken cancellationToken)
    {
        var created = await _listingsService.CreateBoardingHouseAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    /// <summary>Updates the preliminary safety checklist of an owned boarding house.</summary>
    [HttpPatch("boarding-houses/{boardingHouseId:guid}/safety-checklist")]
    [ProducesResponseType(typeof(BoardingHouseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BoardingHouseDto>> UpdateSafetyChecklist(
        Guid boardingHouseId,
        [FromBody] UpdateSafetyChecklistRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _listingsService.UpdateSafetyChecklistAsync(boardingHouseId, request, cancellationToken));

    /// <summary>Creates a new room inside an owned boarding house.</summary>
    [HttpPost("boarding-houses/{boardingHouseId:guid}/rooms")]
    [ProducesResponseType(typeof(RoomDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RoomDetailDto>> CreateRoom(
        Guid boardingHouseId,
        [FromBody] CreateOrUpdateRoomRequest request,
        CancellationToken cancellationToken)
    {
        var created = await _listingsService.CreateRoomAsync(boardingHouseId, request, cancellationToken);
        return CreatedAtAction(nameof(GetMyRoom), new { id = created.Id }, created);
    }

    /// <summary>Gets details of an owned room.</summary>
    [HttpGet("rooms/{id:guid}")]
    [ProducesResponseType(typeof(RoomDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoomDetailDto>> GetMyRoom(Guid id, CancellationToken cancellationToken) =>
        Ok(await _listingsService.GetMyRoomByIdAsync(id, cancellationToken));

    /// <summary>Updates details and transparent fees of an owned room.</summary>
    [HttpPut("rooms/{id:guid}")]
    [ProducesResponseType(typeof(RoomDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<RoomDetailDto>> UpdateRoom(
        Guid id,
        [FromBody] CreateOrUpdateRoomRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _listingsService.UpdateRoomAsync(id, request, cancellationToken));

    /// <summary>Deletes an owned room when no active escrow exists.</summary>
    [HttpDelete("rooms/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteRoom(Guid id, CancellationToken cancellationToken)
    {
        await _listingsService.DeleteRoomAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Uploads a room image (max 5 MB) or 15s walkthrough video (max 30 MB) with magic bytes verification.</summary>
    [HttpPost("rooms/{id:guid}/media")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxUploadRequestBytes)]
    [ProducesResponseType(typeof(RoomMediaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<RoomMediaDto>> UploadMedia(
        Guid id,
        IFormFile file,
        [FromForm] int displayOrder,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            throw new DomainException(ErrorCodes.ValidationError, "Vui lòng chọn tệp ảnh hoặc video hợp lệ.");
        }

        await using var stream = file.OpenReadStream();
        var request = new MediaUploadRequest(stream, file.FileName, file.ContentType, file.Length, displayOrder);
        var saved = await _listingsService.UploadRoomMediaAsync(id, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, saved);
    }

    /// <summary>1-Click Publish: validates transparent fees and at least 1 media before publishing.</summary>
    [HttpPost("rooms/{id:guid}/publish")]
    [ProducesResponseType(typeof(RoomDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RoomDetailDto>> PublishRoom(Guid id, CancellationToken cancellationToken) =>
        Ok(await _listingsService.PublishRoomAsync(id, cancellationToken));

    /// <summary>Updates room status and automatically unpublishes when leaving Vacant in a DB transaction.</summary>
    [HttpPatch("rooms/{id:guid}/status")]
    [ProducesResponseType(typeof(RoomDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RoomDetailDto>> ChangeStatus(
        Guid id,
        [FromBody] ChangeRoomStatusRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _listingsService.ChangeRoomStatusAsync(id, request, cancellationToken));

    /// <summary>Creates a monthly utility bill and returns a ready-to-copy Zalo message template.</summary>
    [HttpPost("rooms/{id:guid}/bills")]
    [ProducesResponseType(typeof(MonthlyBillDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MonthlyBillDto>> CreateBill(
        Guid id,
        [FromBody] CreateMonthlyBillRequest request,
        CancellationToken cancellationToken)
    {
        var bill = await _billingService.CreateBillAsync(id, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, bill);
    }

    /// <summary>Lists monthly bills for an owned room.</summary>
    [HttpGet("rooms/{id:guid}/bills")]
    [ProducesResponseType(typeof(IReadOnlyList<MonthlyBillDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<MonthlyBillDto>>> GetBills(
        Guid id,
        CancellationToken cancellationToken) =>
        Ok(await _billingService.GetBillsForRoomAsync(id, cancellationToken));
}
