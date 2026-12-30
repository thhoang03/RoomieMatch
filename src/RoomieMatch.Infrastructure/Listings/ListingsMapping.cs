using FluentValidation;
using RoomieMatch.Application.Billing;
using RoomieMatch.Application.Listings;
using RoomieMatch.Domain.Common;
using RoomieMatch.Domain.Listings;

namespace RoomieMatch.Infrastructure.Listings;

internal static class ListingsMapping
{
    public static void ThrowIfInvalid<T>(IValidator<T> validator, T instance)
    {
        var result = validator.Validate(instance);
        if (result.IsValid)
        {
            return;
        }

        var first = result.Errors[0];
        var code = string.IsNullOrWhiteSpace(first.ErrorCode) ? ErrorCodes.ValidationError : first.ErrorCode;
        throw new DomainException(code, first.ErrorMessage, 400);
    }

    public static RoomSpecs ToRoomSpecs(CreateOrUpdateRoomRequest request) => new(
        request.RoomCode,
        request.AreaSqm,
        request.MonthlyRentVnd,
        request.DepositAmountVnd,
        request.ElectricityRatePerKwh,
        request.WaterFeeDescription,
        request.ServiceFeeVnd,
        request.HasAc,
        request.HasWaterHeater,
        request.WalkthroughVideoUrl);

    public static RoomMediaDto ToDto(RoomMedia media) => new(
        media.Id,
        media.MediaType,
        media.Url,
        media.ContentType,
        media.SizeBytes,
        media.DisplayOrder);

    public static BoardingHouseDto ToDto(BoardingHouse house) => new(
        house.Id,
        house.Name,
        house.Area,
        house.Area.ToDisplayName(),
        house.AddressDetail,
        house.DistanceToFptKm,
        new SafetyChecklistDto(
            house.HasFireExtinguisher,
            house.HasSecondExit,
            house.HasFingerprintLock,
            house.HasSafeEvChargingArea),
        ListingConstants.SafetyDisclaimer,
        house.Rooms.Count,
        house.Rooms.Count(r => r.Status == RoomStatus.Vacant));

    // EARS[SAAS-003]: Always return exact preliminary safety disclaimer on room details.
    public static RoomDetailDto ToDetailDto(Room room, BoardingHouse house, DateTimeOffset nowUtc) => new(
        room.Id,
        house.Id,
        house.Name,
        house.Area.ToDisplayName(),
        house.Area,
        house.AddressDetail,
        house.DistanceToFptKm,
        room.RoomCode,
        room.Status,
        room.IsPublishedToMarketplace,
        room.AreaSqm,
        room.MonthlyRentVnd,
        room.DepositAmountVnd,
        room.ElectricityRatePerKwh,
        room.WaterFeeDescription,
        room.ServiceFeeVnd,
        room.HasAc,
        room.HasWaterHeater,
        room.WalkthroughVideoUrl,
        room.IsBlueTickVerified,
        room.SafetyInspectedAtUtc,
        room.IsVipBoostActive(nowUtc),
        room.VipBoostExpiresAtUtc,
        new SafetyChecklistDto(
            house.HasFireExtinguisher,
            house.HasSecondExit,
            house.HasFingerprintLock,
            house.HasSafeEvChargingArea),
        ListingConstants.SafetyDisclaimer,
        room.MediaItems.OrderBy(m => m.DisplayOrder).Select(ToDto).ToList(),
        room.UpdatedAtUtc);

    public static MonthlyBillDto ToDto(MonthlyBill bill) => new(
        bill.Id,
        bill.RoomId,
        bill.BillingYear,
        bill.BillingMonth,
        bill.MonthlyRentVnd,
        bill.ElectricOld,
        bill.ElectricNew,
        bill.ElectricityRatePerKwh,
        bill.ElectricCostVnd,
        bill.WaterOld,
        bill.WaterNew,
        bill.WaterRatePerUnitVnd,
        bill.WaterCostVnd,
        bill.ServiceFeeVnd,
        bill.TotalAmountVnd,
        bill.ZaloMessageTemplate,
        bill.CreatedAtUtc);
}
