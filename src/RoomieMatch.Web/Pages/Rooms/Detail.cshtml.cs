using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RoomieMatch.Application.Listings;
using RoomieMatch.Domain.Common;

namespace RoomieMatch.Web.Pages.Rooms;

public sealed class DetailModel : PageModel
{
    private readonly IRoomCatalogService _catalogService;

    public DetailModel(IRoomCatalogService catalogService)
    {
        _catalogService = catalogService;
    }

    public RoomDetailDto? Room { get; private set; }

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            Room = await _catalogService.GetPublicRoomDetailAsync(id, cancellationToken);
            return Page();
        }
        catch (DomainException ex) when (ex.HttpStatusCode == 404)
        {
            return NotFound();
        }
    }
}
