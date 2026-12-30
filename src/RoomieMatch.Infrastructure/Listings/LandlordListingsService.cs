using FluentValidation;
using Microsoft.EntityFrameworkCore;
using RoomieMatch.Application.Contracts;
using RoomieMatch.Application.Listings;
using RoomieMatch.Domain.Common;
using RoomieMatch.Domain.Listings;
using RoomieMatch.Infrastructure.Persistence;

namespace RoomieMatch.Infrastructure.Listings;

internal sealed class LandlordListingsService : ILandlordListingsService
{
    private readonly AppDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly IRoomReservationGuard _reservationGuard;
    private readonly ISafeMediaStorage _mediaStorage;
    private readonly IValidator<CreateBoardingHouseRequest> _houseValidator;
    private readonly IValidator<CreateOrUpdateRoomRequest> _roomValidator;
    private readonly IValidator<ChangeRoomStatusRequest> _statusValidator;

    public LandlordListingsService(
        AppDbContext dbContext,
        ICurrentUserService currentUser,
        IRoomReservationGuard reservationGuard,
        ISafeMediaStorage mediaStorage,
        IValidator<CreateBoardingHouseRequest> houseValidator,
        IValidator<CreateOrUpdateRoomRequest> roomValidator,
        IValidator<ChangeRoomStatusRequest> statusValidator)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _reservationGuard = reservationGuard;
        _mediaStorage = mediaStorage;
        _houseValidator = houseValidator;
        _roomValidator = roomValidator;
        _statusValidator = statusValidator;
    }

    public async Task<IReadOnlyList<BoardingHouseDto>> GetMyBoardingHousesAsync(CancellationToken cancellationToken)
    {
        var landlordId = RequireLandlordId();
        var houses = await _dbContext.BoardingHouses
            .AsNoTracking()
            .Include(h => h.Rooms)
            .Where(h => h.LandlordId == landlordId)
            .ToListAsync(cancellationToken);

        return houses.Select(ListingsMapping.ToDto).ToList();
    }

    public async Task<BoardingHouseDto> CreateBoardingHouseAsync(
        CreateBoardingHouseRequest request,
        CancellationToken cancellationToken)
    {
        var landlordId = RequireLandlordId();
        ListingsMapping.ThrowIfInvalid(_houseValidator, request);

        var checklist = new SafetyChecklist(
            request.SafetyChecklist.HasFireExtinguisher,
            request.SafetyChecklist.HasSecondExit,
            request.SafetyChecklist.HasFingerprintLock,
            request.SafetyChecklist.HasSafeEvChargingArea);

        var house = BoardingHouse.Create(
            landlordId, request.Name, request.Area, request.AddressDetail, request.DistanceToFptKm, checklist);

        _dbContext.BoardingHouses.Add(house);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return ListingsMapping.ToDto(house);
    }

    public async Task<BoardingHouseDto> UpdateSafetyChecklistAsync(
        Guid boardingHouseId,
        UpdateSafetyChecklistRequest request,
        CancellationToken cancellationToken)
    {
        var landlordId = RequireLandlordId();
        var house = await _dbContext.BoardingHouses
            .Include(h => h.Rooms)
            .FirstOrDefaultAsync(h => h.Id == boardingHouseId, cancellationToken)
            ?? throw new DomainException(ErrorCodes.NotFound, "Không tìm thấy khu trọ.", 404);

        house.EnsureOwner(landlordId);
        house.UpdateSafetyChecklist(new SafetyChecklist(
            request.HasFireExtinguisher,
            request.HasSecondExit,
            request.HasFingerprintLock,
            request.HasSafeEvChargingArea));

        await _dbContext.SaveChangesAsync(cancellationToken);
        return ListingsMapping.ToDto(house);
    }

    public async Task<RoomDetailDto> CreateRoomAsync(
        Guid boardingHouseId,
        CreateOrUpdateRoomRequest request,
        CancellationToken cancellationToken)
    {
        var landlordId = RequireLandlordId();
        ListingsMapping.ThrowIfInvalid(_roomValidator, request);

        var house = await _dbContext.BoardingHouses
            .FirstOrDefaultAsync(h => h.Id == boardingHouseId, cancellationToken)
            ?? throw new DomainException(ErrorCodes.NotFound, "Không tìm thấy khu trọ.", 404);

        house.EnsureOwner(landlordId);
        var normalizedCode = request.RoomCode.Trim().ToUpperInvariant();
        var duplicate = await _dbContext.Rooms
            .AnyAsync(r => r.BoardingHouseId == boardingHouseId && r.RoomCode == normalizedCode, cancellationToken);

        if (duplicate)
        {
            throw new DomainException(ErrorCodes.ValidationError, $"Mã phòng '{normalizedCode}' đã tồn tại trong khu trọ.", 409);
        }

        var room = Room.Create(boardingHouseId, ListingsMapping.ToRoomSpecs(request));
        _dbContext.Rooms.Add(room);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return ListingsMapping.ToDetailDto(room, house, DateTimeOffset.UtcNow);
    }

    public async Task<RoomDetailDto> GetMyRoomByIdAsync(Guid roomId, CancellationToken cancellationToken)
    {
        var (room, house) = await LoadOwnedRoomAsync(roomId, cancellationToken);
        return ListingsMapping.ToDetailDto(room, house, DateTimeOffset.UtcNow);
    }

    public async Task<RoomDetailDto> UpdateRoomAsync(
        Guid roomId,
        CreateOrUpdateRoomRequest request,
        CancellationToken cancellationToken)
    {
        ListingsMapping.ThrowIfInvalid(_roomValidator, request);
        var (room, house) = await LoadOwnedRoomAsync(roomId, cancellationToken);

        room.UpdateDetails(ListingsMapping.ToRoomSpecs(request));
        await _dbContext.SaveChangesAsync(cancellationToken);
        return ListingsMapping.ToDetailDto(room, house, DateTimeOffset.UtcNow);
    }

    public async Task DeleteRoomAsync(Guid roomId, CancellationToken cancellationToken)
    {
        var (room, _) = await LoadOwnedRoomAsync(roomId, cancellationToken);
        if (await _reservationGuard.HasActiveEscrowAsync(roomId, cancellationToken))
        {
            throw new DomainException(
                ErrorCodes.RoomActiveEscrowExists,
                "Không thể xóa phòng đang có giao dịch cọc Escrow giữ chỗ.",
                409);
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        _dbContext.Rooms.Remove(room);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<RoomMediaDto> UploadRoomMediaAsync(
        Guid roomId,
        MediaUploadRequest request,
        CancellationToken cancellationToken)
    {
        var (room, _) = await LoadOwnedRoomAsync(roomId, cancellationToken);
        var saved = await _mediaStorage.SaveAsync(request, cancellationToken);

        var media = room.AddMedia(
            saved.MediaType, saved.Url, request.OriginalFileName, saved.ContentType, saved.SizeBytes, request.DisplayOrder);

        _dbContext.RoomMedia.Add(media);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return ListingsMapping.ToDto(media);
    }

    // EARS[SAAS-001]: 1-Click Publish enforces transparent fee fields and at least 1 media item.
    public async Task<RoomDetailDto> PublishRoomAsync(Guid roomId, CancellationToken cancellationToken)
    {
        var (room, house) = await LoadOwnedRoomAsync(roomId, cancellationToken);
        room.PublishToMarketplace();
        await _dbContext.SaveChangesAsync(cancellationToken);
        return ListingsMapping.ToDetailDto(room, house, DateTimeOffset.UtcNow);
    }

    // EARS[SAAS-002]: Update status and auto-unpublish inside the same database transaction.
    public async Task<RoomDetailDto> ChangeRoomStatusAsync(
        Guid roomId,
        ChangeRoomStatusRequest request,
        CancellationToken cancellationToken)
    {
        ListingsMapping.ThrowIfInvalid(_statusValidator, request);
        var (room, house) = await LoadOwnedRoomAsync(roomId, cancellationToken);

        if (request.Status != RoomStatus.Vacant
            && await _reservationGuard.HasActiveEscrowAsync(roomId, cancellationToken))
        {
            throw new DomainException(
                ErrorCodes.RoomActiveEscrowExists,
                "Không thể chuyển trạng thái phòng thủ công khi đang có cọc Escrow giữ chỗ.",
                409);
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        room.ChangeStatus(request.Status);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ListingsMapping.ToDetailDto(room, house, DateTimeOffset.UtcNow);
    }

    // EARS[SAAS-006]: Strictly resolve landlord identity from ClaimsPrincipal, never from request body.
    private Guid RequireLandlordId()
    {
        if (!_currentUser.UserId.HasValue || _currentUser.UserId.Value == Guid.Empty)
        {
            throw new DomainException(ErrorCodes.Forbidden, "Không xác định được danh tính chủ nhà.", 401);
        }

        return _currentUser.UserId.Value;
    }

    private async Task<(Room Room, BoardingHouse House)> LoadOwnedRoomAsync(
        Guid roomId,
        CancellationToken cancellationToken)
    {
        var landlordId = RequireLandlordId();
        var room = await _dbContext.Rooms
            .Include(r => r.BoardingHouse)
            .Include(r => r.MediaItems)
            .FirstOrDefaultAsync(r => r.Id == roomId, cancellationToken)
            ?? throw new DomainException(ErrorCodes.NotFound, "Không tìm thấy phòng.", 404);

        var house = room.BoardingHouse
            ?? throw new DomainException(ErrorCodes.NotFound, "Không tìm thấy khu trọ của phòng.", 404);

        house.EnsureOwner(landlordId);
        return (room, house);
    }
}
