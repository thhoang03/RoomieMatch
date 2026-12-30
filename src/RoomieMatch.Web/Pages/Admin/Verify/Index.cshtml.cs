using Microsoft.AspNetCore.Mvc.RazorPages;
using RoomieMatch.Application.Contracts;
using RoomieMatch.Application.Listings;
using RoomieMatch.Domain.Listings;

namespace RoomieMatch.Web.Pages.Admin.Verify;

public sealed class IndexModel : PageModel
{
    private readonly IAdminVerifyService _adminVerifyService;
    private readonly ICurrentUserService _currentUser;

    public IndexModel(IAdminVerifyService adminVerifyService, ICurrentUserService currentUser)
    {
        _adminVerifyService = adminVerifyService;
        _currentUser = currentUser;
    }

    public bool IsAuthorizedAdmin { get; private set; }
    public IReadOnlyList<AdminVerificationRoomDto> Queue { get; private set; } = [];
    public string SafetyDisclaimer => ListingConstants.SafetyDisclaimer;

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        IsAuthorizedAdmin = _currentUser.IsAuthenticated
            && string.Equals(_currentUser.Role, "Admin", StringComparison.OrdinalIgnoreCase);

        if (!IsAuthorizedAdmin)
        {
            return;
        }

        Queue = await _adminVerifyService.GetPendingVerificationRoomsAsync(cancellationToken);
    }
}
