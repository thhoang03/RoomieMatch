using RoomieMatch.Domain.Listings;

namespace RoomieMatch.Application.Listings;

public sealed record SafetyChecklistDto(
    bool HasFireExtinguisher,
    bool HasSecondExit,
    bool HasFingerprintLock,
    bool HasSafeEvChargingArea);

public sealed record CreateBoardingHouseRequest(
    string Name,
    HoaLacArea Area,
    string AddressDetail,
    decimal DistanceToFptKm,
    SafetyChecklistDto SafetyChecklist);

public sealed record UpdateSafetyChecklistRequest(
    bool HasFireExtinguisher,
    bool HasSecondExit,
    bool HasFingerprintLock,
    bool HasSafeEvChargingArea);

public sealed record CreateOrUpdateRoomRequest(
    string RoomCode,
    decimal AreaSqm,
    decimal MonthlyRentVnd,
    decimal DepositAmountVnd,
    decimal ElectricityRatePerKwh,
    string WaterFeeDescription,
    decimal ServiceFeeVnd,
    bool HasAc,
    bool HasWaterHeater,
    string? WalkthroughVideoUrl = null);

public sealed record ChangeRoomStatusRequest(RoomStatus Status);

public sealed record RoomSearchQuery(
    HoaLacArea? Area = null,
    decimal? MinPrice = null,
    decimal? MaxPrice = null,
    bool? HasAc = null,
    bool? HasWaterHeater = null,
    bool? BlueTickOnly = null,
    int Page = 1,
    int PageSize = 12);

public sealed record ActivateVipRequest(int DurationDays = ListingConstants.VipBoostDurationDays);

public sealed record MediaUploadRequest(
    Stream Content,
    string OriginalFileName,
    string ContentType,
    long SizeBytes,
    int DisplayOrder = 0);

public sealed record SavedMediaResult(
    string Url,
    string SafeFileName,
    string ContentType,
    long SizeBytes,
    RoomMediaType MediaType);

public sealed record RoomMediaDto(
    Guid Id,
    RoomMediaType MediaType,
    string Url,
    string ContentType,
    long SizeBytes,
    int DisplayOrder);

public sealed record RoomListItemDto(
    Guid Id,
    Guid BoardingHouseId,
    string BoardingHouseName,
    string AreaName,
    HoaLacArea Area,
    decimal DistanceToFptKm,
    string RoomCode,
    decimal AreaSqm,
    decimal MonthlyRentVnd,
    decimal DepositAmountVnd,
    decimal ElectricityRatePerKwh,
    string WaterFeeDescription,
    decimal ServiceFeeVnd,
    bool HasAc,
    bool HasWaterHeater,
    string? WalkthroughVideoUrl,
    string? ThumbnailUrl,
    bool IsBlueTickVerified,
    bool IsVipBoosted,
    DateTimeOffset? VipBoostExpiresAtUtc,
    DateTimeOffset UpdatedAtUtc);

public sealed record RoomDetailDto(
    Guid Id,
    Guid BoardingHouseId,
    string BoardingHouseName,
    string AreaName,
    HoaLacArea Area,
    string AddressDetail,
    decimal DistanceToFptKm,
    string RoomCode,
    RoomStatus Status,
    bool IsPublishedToMarketplace,
    decimal AreaSqm,
    decimal MonthlyRentVnd,
    decimal DepositAmountVnd,
    decimal ElectricityRatePerKwh,
    string WaterFeeDescription,
    decimal ServiceFeeVnd,
    bool HasAc,
    bool HasWaterHeater,
    string? WalkthroughVideoUrl,
    bool IsBlueTickVerified,
    DateTimeOffset? SafetyInspectedAtUtc,
    bool IsVipBoosted,
    DateTimeOffset? VipBoostExpiresAtUtc,
    SafetyChecklistDto SafetyChecklist,
    string SafetyDisclaimer,
    IReadOnlyList<RoomMediaDto> Media,
    DateTimeOffset UpdatedAtUtc);

public sealed record BoardingHouseDto(
    Guid Id,
    string Name,
    HoaLacArea Area,
    string AreaName,
    string AddressDetail,
    decimal DistanceToFptKm,
    SafetyChecklistDto SafetyChecklist,
    string SafetyDisclaimer,
    int RoomCount,
    int VacantRoomCount);

public sealed record AdminVerificationRoomDto(
    Guid Id,
    Guid BoardingHouseId,
    string BoardingHouseName,
    string AreaName,
    string RoomCode,
    decimal MonthlyRentVnd,
    bool IsBlueTickVerified,
    DateTimeOffset? SafetyInspectedAtUtc,
    bool IsVipBoosted,
    DateTimeOffset? VipBoostExpiresAtUtc,
    string? WalkthroughVideoUrl,
    IReadOnlyList<RoomMediaDto> Media,
    decimal VerificationFeeVnd,
    decimal VipBoostFeeVnd);

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);
