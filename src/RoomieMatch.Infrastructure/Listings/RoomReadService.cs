using Microsoft.EntityFrameworkCore;
using RoomieMatch.Application.Contracts;
using RoomieMatch.Domain.Listings;
using RoomieMatch.Infrastructure.Persistence;

namespace RoomieMatch.Infrastructure.Listings;

/// <summary>
/// Real implementation of IRoomReadService owned by Dev 2 so Dev 1 can render
/// the back side of Dual-Profile swipe cards without coupling to Listings domain entities.
/// </summary>
internal sealed class RoomReadService : IRoomReadService
{
    private readonly AppDbContext _dbContext;

    public RoomReadService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // EARS[SAAS-005]: Only expose rooms that are Vacant and actively published to the marketplace.
    public async Task<RoomSummaryDto?> GetPublicRoomSummaryAsync(
        Guid roomId,
        CancellationToken cancellationToken)
    {
        var row = await _dbContext.Rooms
            .AsNoTracking()
            .Where(r => r.Id == roomId && r.Status == RoomStatus.Vacant && r.IsPublishedToMarketplace)
            .Select(r => new
            {
                r.Id,
                r.RoomCode,
                BoardingHouseName = r.BoardingHouse != null ? r.BoardingHouse.Name : string.Empty,
                Area = r.BoardingHouse != null ? r.BoardingHouse.Area : HoaLacArea.TanXa,
                r.MonthlyRentVnd,
                r.AreaSqm,
                r.IsBlueTickVerified,
                r.WalkthroughVideoUrl
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return null;
        }

        return new RoomSummaryDto(
            row.Id,
            row.RoomCode,
            row.BoardingHouseName,
            row.Area.ToDisplayName(),
            row.MonthlyRentVnd,
            row.AreaSqm,
            row.IsBlueTickVerified,
            row.WalkthroughVideoUrl);
    }
}
