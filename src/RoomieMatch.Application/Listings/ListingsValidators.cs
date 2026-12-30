using FluentValidation;
using RoomieMatch.Domain.Common;
using RoomieMatch.Domain.Listings;

namespace RoomieMatch.Application.Listings;

public sealed class CreateBoardingHouseRequestValidator : AbstractValidator<CreateBoardingHouseRequest>
{
    public CreateBoardingHouseRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithErrorCode(ErrorCodes.ValidationError)
            .MaximumLength(ListingConstants.MaxBoardingHouseNameLength);

        RuleFor(x => x.Area)
            .IsInEnum().WithErrorCode(ErrorCodes.ValidationError);

        RuleFor(x => x.AddressDetail)
            .NotEmpty().WithErrorCode(ErrorCodes.ValidationError)
            .MaximumLength(ListingConstants.MaxAddressDetailLength);

        RuleFor(x => x.DistanceToFptKm)
            .InclusiveBetween(0m, 50m).WithErrorCode(ErrorCodes.ValidationError);

        RuleFor(x => x.SafetyChecklist)
            .NotNull().WithErrorCode(ErrorCodes.ValidationError);
    }
}

public sealed class CreateOrUpdateRoomRequestValidator : AbstractValidator<CreateOrUpdateRoomRequest>
{
    public CreateOrUpdateRoomRequestValidator()
    {
        RuleFor(x => x.RoomCode)
            .NotEmpty().WithErrorCode(ErrorCodes.ValidationError)
            .MaximumLength(ListingConstants.MaxRoomCodeLength);

        RuleFor(x => x.AreaSqm)
            .GreaterThanOrEqualTo(0m).WithErrorCode(ErrorCodes.ValidationError);

        RuleFor(x => x.MonthlyRentVnd)
            .GreaterThanOrEqualTo(0m).WithErrorCode(ErrorCodes.ValidationError);

        RuleFor(x => x.DepositAmountVnd)
            .GreaterThanOrEqualTo(0m).WithErrorCode(ErrorCodes.ValidationError);

        RuleFor(x => x.ElectricityRatePerKwh)
            .GreaterThanOrEqualTo(0m).WithErrorCode(ErrorCodes.ValidationError);

        RuleFor(x => x.WaterFeeDescription)
            .MaximumLength(ListingConstants.MaxWaterFeeDescriptionLength);

        RuleFor(x => x.ServiceFeeVnd)
            .GreaterThanOrEqualTo(0m).WithErrorCode(ErrorCodes.ValidationError);

        RuleFor(x => x.WalkthroughVideoUrl)
            .MaximumLength(ListingConstants.MaxUrlLength)
            .When(x => !string.IsNullOrWhiteSpace(x.WalkthroughVideoUrl));
    }
}

public sealed class ChangeRoomStatusRequestValidator : AbstractValidator<ChangeRoomStatusRequest>
{
    public ChangeRoomStatusRequestValidator()
    {
        RuleFor(x => x.Status)
            .IsInEnum().WithErrorCode(ErrorCodes.ValidationError);
    }
}

public sealed class RoomSearchQueryValidator : AbstractValidator<RoomSearchQuery>
{
    public const int MaxPageSize = 50;

    public RoomSearchQueryValidator()
    {
        RuleFor(x => x.Area)
            .IsInEnum()
            .When(x => x.Area.HasValue);

        RuleFor(x => x.MinPrice)
            .GreaterThanOrEqualTo(0m)
            .When(x => x.MinPrice.HasValue);

        RuleFor(x => x.MaxPrice)
            .GreaterThanOrEqualTo(0m)
            .When(x => x.MaxPrice.HasValue);

        RuleFor(x => x.MaxPrice)
            .GreaterThanOrEqualTo(x => x.MinPrice!.Value)
            .When(x => x.MinPrice.HasValue && x.MaxPrice.HasValue)
            .WithMessage("Giá tối đa phải lớn hơn hoặc bằng giá tối thiểu.");

        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1);

        // EARS[SAAS-005]: Cap pageSize at 50 to protect query latency.
        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, MaxPageSize)
            .WithMessage("pageSize phải nằm trong khoảng từ 1 đến 50.");
    }
}

public sealed class ActivateVipRequestValidator : AbstractValidator<ActivateVipRequest>
{
    public ActivateVipRequestValidator()
    {
        RuleFor(x => x.DurationDays)
            .InclusiveBetween(1, 365)
            .WithErrorCode(ErrorCodes.ValidationError);
    }
}
