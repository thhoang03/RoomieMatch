using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RoomieMatch.Application.Listings;
using RoomieMatch.Domain.Common;
using RoomieMatch.Domain.Listings;

namespace RoomieMatch.Web.Pages.Rooms;

public sealed class IndexModel : PageModel
{
    private readonly IRoomCatalogService _catalogService;

    public IndexModel(IRoomCatalogService catalogService)
    {
        _catalogService = catalogService;
    }

    [BindProperty(SupportsGet = true)] public HoaLacArea? Area { get; set; }
    [BindProperty(SupportsGet = true)] public decimal? MinPrice { get; set; }
    [BindProperty(SupportsGet = true)] public decimal? MaxPrice { get; set; }
    [BindProperty(SupportsGet = true)] public bool HasAc { get; set; }
    [BindProperty(SupportsGet = true)] public bool HasWaterHeater { get; set; }
    [BindProperty(SupportsGet = true)] public bool BlueTickOnly { get; set; }
    [BindProperty(SupportsGet = true)] public int PageNumber { get; set; } = 1;

    public PagedResult<RoomListItemDto> Results { get; private set; } = new([], 1, 12, 0, 0);
    public string? ErrorMessage { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var query = new RoomSearchQuery(
            Area: Area,
            MinPrice: MinPrice,
            MaxPrice: MaxPrice,
            HasAc: HasAc ? true : null,
            HasWaterHeater: HasWaterHeater ? true : null,
            BlueTickOnly: BlueTickOnly ? true : null,
            Page: PageNumber < 1 ? 1 : PageNumber,
            PageSize: 12);

        try
        {
            Results = await _catalogService.SearchPublicRoomsAsync(query, cancellationToken);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
            Results = new([], 1, 12, 0, 0);
        }
    }
}
