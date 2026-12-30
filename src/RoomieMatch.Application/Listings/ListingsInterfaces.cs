namespace RoomieMatch.Application.Listings;

public interface ISafeMediaStorage
{
    Task<SavedMediaResult> SaveAsync(MediaUploadRequest request, CancellationToken cancellationToken);
}

public interface ILandlordListingsService
{
    Task<IReadOnlyList<BoardingHouseDto>> GetMyBoardingHousesAsync(CancellationToken cancellationToken);
    Task<BoardingHouseDto> CreateBoardingHouseAsync(CreateBoardingHouseRequest request, CancellationToken cancellationToken);
    Task<BoardingHouseDto> UpdateSafetyChecklistAsync(Guid boardingHouseId, UpdateSafetyChecklistRequest request, CancellationToken cancellationToken);
    Task<RoomDetailDto> CreateRoomAsync(Guid boardingHouseId, CreateOrUpdateRoomRequest request, CancellationToken cancellationToken);
    Task<RoomDetailDto> GetMyRoomByIdAsync(Guid roomId, CancellationToken cancellationToken);
    Task<RoomDetailDto> UpdateRoomAsync(Guid roomId, CreateOrUpdateRoomRequest request, CancellationToken cancellationToken);
    Task DeleteRoomAsync(Guid roomId, CancellationToken cancellationToken);
    Task<RoomMediaDto> UploadRoomMediaAsync(Guid roomId, MediaUploadRequest request, CancellationToken cancellationToken);
    Task<RoomDetailDto> PublishRoomAsync(Guid roomId, CancellationToken cancellationToken);
    Task<RoomDetailDto> ChangeRoomStatusAsync(Guid roomId, ChangeRoomStatusRequest request, CancellationToken cancellationToken);
}

public interface IRoomCatalogService
{
    Task<PagedResult<RoomListItemDto>> SearchPublicRoomsAsync(RoomSearchQuery query, CancellationToken cancellationToken);
    Task<RoomDetailDto> GetPublicRoomDetailAsync(Guid roomId, CancellationToken cancellationToken);
}

public interface IAdminVerifyService
{
    Task<IReadOnlyList<AdminVerificationRoomDto>> GetPendingVerificationRoomsAsync(CancellationToken cancellationToken);
    Task<RoomDetailDto> VerifyBlueTickAsync(Guid roomId, CancellationToken cancellationToken);
    Task<RoomDetailDto> ActivateVipAsync(Guid roomId, ActivateVipRequest request, CancellationToken cancellationToken);
}
