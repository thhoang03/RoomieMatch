using FluentValidation;
using Microsoft.EntityFrameworkCore;
using RoomieMatch.Application.Listings;
using RoomieMatch.Domain.Common;
using RoomieMatch.Domain.Listings;
using RoomieMatch.Infrastructure.Persistence;

namespace RoomieMatch.Infrastructure.Listings;

internal sealed class AdminVerifyService : IAdminVerifyService
{
    private readonly AppDbContext _dbContext;
    private readonly IValidator<ActivateVipRequest> _vipValidator;

    public AdminVerifyService(AppDbContext dbContext, IValidator<ActivateVipRequest> vipValidator)
    {
        _dbContext = dbContext;
        _vipValidator = vipValidator;
    }

    public async Task<IReadOnlyList<AdminVerificationRoomDto>> GetPendingVerificationRoomsAsync(
        CancellationToken cancellationToken)
    {
        var nowUtc = DateTimeOffset.UtcNow;
        var rooms = await _dbContext.Rooms
            .AsNoTracking()
            .Include(r => r.BoardingHouse)
            .Include(r => r.MediaItems)
            .Where(r => !r.IsBlueTickVerified)
            .ToListAsync(cancellationToken);

        return rooms
            .OrderByDescending(r => r.UpdatedAtUtc)
            .Select(r => new AdminVerificationRoomDto(
                r.Id,
                r.BoardingHouseId,
                r.BoardingHouse?.Name ?? string.Empty,
                r.BoardingHouse?.Area.ToDisplayName() ?? string.Empty,
                r.RoomCode,
                r.MonthlyRentVnd,
                r.IsBlueTickVerified,
                r.SafetyInspectedAtUtc,
                r.IsVipBoostActive(nowUtc),
                r.VipBoostExpiresAtUtc,
                r.WalkthroughVideoUrl,
                r.MediaItems.OrderBy(m => m.DisplayOrder).Select(ListingsMapping.ToDto).ToList(),
                ListingConstants.BlueTickVerificationFeeVnd,
                ListingConstants.VipListingBoostFeeVnd))
            .ToList();
    }

    // EARS[SAAS-003]: Mark room as Blue Tick verified with preliminary safety inspection timestamp.
    public async Task<RoomDetailDto> VerifyBlueTickAsync(Guid roomId, CancellationToken cancellationToken)
    {
        var (room, house) = await LoadRoomAsync(roomId, cancellationToken);
        var nowUtc = DateTimeOffset.UtcNow;
        room.VerifyBlueTick(nowUtc);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return ListingsMapping.ToDetailDto(room, house, nowUtc);
    }

    public async Task<RoomDetailDto> ActivateVipAsync(
        Guid roomId,
        ActivateVipRequest request,
        CancellationToken cancellationToken)
    {
        ListingsMapping.ThrowIfInvalid(_vipValidator, request);
        var (room, house) = await LoadRoomAsync(roomId, cancellationToken);
        var nowUtc = DateTimeOffset.UtcNow;
        room.ActivateVipBoost(nowUtc, request.DurationDays);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return ListingsMapping.ToDetailDto(room, house, nowUtc);
    }

    private async Task<(Room Room, BoardingHouse House)> LoadRoomAsync(
        Guid roomId,
        CancellationToken cancellationToken)
    {
        var room = await _dbContext.Rooms
            .Include(r => r.BoardingHouse)
            .Include(r => r.MediaItems)
            .FirstOrDefaultAsync(r => r.Id == roomId, cancellationToken)
            ?? throw new DomainException(ErrorCodes.NotFound, "Không tìm thấy phòng.", 404);

        var house = room.BoardingHouse
            ?? throw new DomainException(ErrorCodes.NotFound, "Không tìm thấy khu trọ.", 404);

        return (room, house);
    }
}
