using FluentValidation;
using RoomieMatch.Domain.Common;

namespace RoomieMatch.Application.Billing;

public sealed record CreateMonthlyBillRequest(
    int BillingYear,
    int BillingMonth,
    decimal ElectricOld,
    decimal ElectricNew,
    decimal WaterOld,
    decimal WaterNew,
    decimal WaterRatePerUnitVnd);

public sealed record MonthlyBillDto(
    Guid Id,
    Guid RoomId,
    int BillingYear,
    int BillingMonth,
    decimal MonthlyRentVnd,
    decimal ElectricOld,
    decimal ElectricNew,
    decimal ElectricityRatePerKwh,
    decimal ElectricCostVnd,
    decimal WaterOld,
    decimal WaterNew,
    decimal WaterRatePerUnitVnd,
    decimal WaterCostVnd,
    decimal ServiceFeeVnd,
    decimal TotalAmountVnd,
    string ZaloMessageTemplate,
    DateTimeOffset CreatedAtUtc);

public interface IBillingService
{
    Task<MonthlyBillDto> CreateBillAsync(Guid roomId, CreateMonthlyBillRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<MonthlyBillDto>> GetBillsForRoomAsync(Guid roomId, CancellationToken cancellationToken);
}

public sealed class CreateMonthlyBillRequestValidator : AbstractValidator<CreateMonthlyBillRequest>
{
    public CreateMonthlyBillRequestValidator()
    {
        RuleFor(x => x.BillingYear)
            .GreaterThanOrEqualTo(2024)
            .WithErrorCode(ErrorCodes.ValidationError);

        RuleFor(x => x.BillingMonth)
            .InclusiveBetween(1, 12)
            .WithErrorCode(ErrorCodes.ValidationError);

        RuleFor(x => x.ElectricOld)
            .GreaterThanOrEqualTo(0m)
            .WithErrorCode(ErrorCodes.ValidationError);

        RuleFor(x => x.WaterOld)
            .GreaterThanOrEqualTo(0m)
            .WithErrorCode(ErrorCodes.ValidationError);

        RuleFor(x => x.WaterRatePerUnitVnd)
            .GreaterThanOrEqualTo(0m)
            .WithErrorCode(ErrorCodes.ValidationError);

        // EARS[SAAS-004]: Reject meter readings where New < Old with dedicated error code.
        RuleFor(x => x.ElectricNew)
            .GreaterThanOrEqualTo(x => x.ElectricOld)
            .WithErrorCode(ErrorCodes.BillInvalidMeterReading)
            .WithMessage("Chỉ số điện mới không được nhỏ hơn chỉ số cũ.");

        RuleFor(x => x.WaterNew)
            .GreaterThanOrEqualTo(x => x.WaterOld)
            .WithErrorCode(ErrorCodes.BillInvalidMeterReading)
            .WithMessage("Chỉ số nước mới không được nhỏ hơn chỉ số cũ.");
    }
}
