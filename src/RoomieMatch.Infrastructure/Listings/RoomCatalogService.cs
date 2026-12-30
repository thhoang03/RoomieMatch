using FluentValidation;
using Microsoft.EntityFrameworkCore;
using RoomieMatch.Application.Listings;
using RoomieMatch.Domain.Common;
using RoomieMatch.Domain.Listings;
using RoomieMatch.Infrastructure.Persistence;

namespace RoomieMatch.Infrastructure.Listings;

internal sealed class RoomCatalogService : IRoomCatalogService
{
    private readonly AppDbContext _dbContext;
    private readonly IValidator<RoomSearchQuery> _searchValidator;

    public RoomCatalogService(AppDbContext dbContext, IValidator<RoomSearchQuery> searchValidator)
    {
        _dbContext = dbContext;
        _searchValidator = searchValidator;
    }

    // EARS[SAAS-005]: Public search returns only Vacant + published rooms sorted VIP -> BlueTick -> UpdatedAtUtc desc.
    public async Task<PagedResult<RoomListItemDto>> SearchPublicRoomsAsync(
        RoomSearchQuery query,
        CancellationToken cancellationToken)
    {
        ListingsMapping.ThrowIfInvalid(_searchValidator, query);

        var nowUtc = DateTimeOffset.UtcNow;
        var filtered = BuildFilteredQuery(query);

        var totalCount = await filtered.CountAsync(cancellationToken);
        var projected = await filtered
            .Select(r => new
            {
                r.Id,
                r.BoardingHouseId,
                BoardingHouseName = r.BoardingHouse!.Name,
                r.BoardingHouse.Area,
                r.BoardingHouse.DistanceToFptKm,
                r.RoomCode,
                r.AreaSqm,
                r.MonthlyRentVnd,
                r.DepositAmountVnd,
                r.ElectricityRatePerKwh,
                r.WaterFeeDescription,
                r.ServiceFeeVnd,
                r.HasAc,
                r.HasWaterHeater,
                r.WalkthroughVideoUrl,
                ThumbnailUrl = r.MediaItems
                    .Where(m => m.MediaType == RoomMediaType.Image)
                    .OrderBy(m => m.DisplayOrder)
                    .Select(m => m.Url)
                    .FirstOrDefault(),
                r.IsBlueTickVerified,
                r.VipBoostExpiresAtUtc,
                r.UpdatedAtUtc
            })
            .ToListAsync(cancellationToken);

        // Sort after projection so SQLite and PostgreSQL behave identically on DateTimeOffset.
        var pageItems = projected
            .Select(r => new RoomListItemDto(
                r.Id,
                r.BoardingHouseId,
                r.BoardingHouseName,
                r.Area.ToDisplayName(),
                r.Area,
                r.DistanceToFptKm,
                r.RoomCode,
                r.AreaSqm,
                r.MonthlyRentVnd,
                r.DepositAmountVnd,
                r.ElectricityRatePerKwh,
                r.WaterFeeDescription,
                r.ServiceFeeVnd,
                r.HasAc,
                r.HasWaterHeater,
                r.WalkthroughVideoUrl,
                r.ThumbnailUrl,
                r.IsBlueTickVerified,
                r.VipBoostExpiresAtUtc.HasValue && r.VipBoostExpiresAtUtc.Value > nowUtc,
                r.VipBoostExpiresAtUtc,
                r.UpdatedAtUtc))
            .OrderByDescending(r => r.IsVipBoosted)
            .ThenByDescending(r => r.IsBlueTickVerified)
            .ThenByDescending(r => r.UpdatedAtUtc)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToList();

        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)query.PageSize);
        return new PagedResult<RoomListItemDto>(pageItems, query.Page, query.PageSize, totalCount, totalPages);
    }

    // EARS[SAAS-003]: Return transparent fee breakdown and preliminary safety checklist disclaimer.
    public async Task<RoomDetailDto> GetPublicRoomDetailAsync(Guid roomId, CancellationToken cancellationToken)
    {
        var room = await _dbContext.Rooms
            .AsNoTracking()
            .Include(r => r.BoardingHouse)
            .Include(r => r.MediaItems)
            .FirstOrDefaultAsync(
                r => r.Id == roomId && r.Status == RoomStatus.Vacant && r.IsPublishedToMarketplace,
                cancellationToken)
            ?? throw new DomainException(ErrorCodes.NotFound, "Không tìm thấy phòng đang trống trên sàn.", 404);

        var house = room.BoardingHouse
            ?? throw new DomainException(ErrorCodes.NotFound, "Không tìm thấy thông tin khu trọ.", 404);

        return ListingsMapping.ToDetailDto(room, house, DateTimeOffset.UtcNow);
    }

    private IQueryable<Room> BuildFilteredQuery(RoomSearchQuery query)
    {
        var q = _dbContext.Rooms
            .AsNoTracking()
            .Where(r => r.Status == RoomStatus.Vacant && r.IsPublishedToMarketplace);

        if (query.Area.HasValue)
        {
            q = q.Where(r => r.BoardingHouse != null && r.BoardingHouse.Area == query.Area.Value);
        }

        if (query.MinPrice.HasValue)
        {
            q = q.Where(r => r.MonthlyRentVnd >= query.MinPrice.Value);
        }

        if (query.MaxPrice.HasValue)
        {
            q = q.Where(r => r.MonthlyRentVnd <= query.MaxPrice.Value);
        }

        if (query.HasAc.HasValue)
        {
            q = q.Where(r => r.HasAc == query.HasAc.Value);
        }

        if (query.HasWaterHeater.HasValue)
        {
            q = q.Where(r => r.HasWaterHeater == query.HasWaterHeater.Value);
        }

        if (query.BlueTickOnly == true)
        {
            q = q.Where(r => r.IsBlueTickVerified);
        }

        return q;
    }
}
