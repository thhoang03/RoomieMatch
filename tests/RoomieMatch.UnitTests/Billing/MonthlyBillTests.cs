using FluentAssertions;
using RoomieMatch.Application.Billing;
using RoomieMatch.Domain.Common;
using RoomieMatch.Domain.Listings;

namespace RoomieMatch.UnitTests.Billing;

public sealed class MonthlyBillTests
{
    [Fact]
    public void Create_WithValidReadings_ShouldComputeTotalsAndZaloTemplate()
    {
        // EARS[SAAS-004]
        var bill = MonthlyBill.Create(new MonthlyBillInput(
            RoomId: Guid.NewGuid(),
            RoomCode: "p201",
            BillingYear: 2026,
            BillingMonth: 12,
            MonthlyRentVnd: 3_000_000m,
            ElectricOld: 100m,
            ElectricNew: 150m,
            ElectricityRatePerKwh: 3_500m,
            WaterOld: 10m,
            WaterNew: 14m,
            WaterRatePerUnitVnd: 25_000m,
            ServiceFeeVnd: 150_000m));

        bill.ElectricCostVnd.Should().Be(175_000m);
        bill.WaterCostVnd.Should().Be(100_000m);
        bill.TotalAmountVnd.Should().Be(3_425_000m);
        bill.ZaloMessageTemplate.Should().Contain("PHÒNG P201");
        bill.ZaloMessageTemplate.Should().Contain("12/2026");
        bill.ZaloMessageTemplate.Should().Contain("3,425,000");
    }

    [Fact]
    public void Create_WithEqualReadings_ShouldProduceZeroUtilityCost()
    {
        var bill = MonthlyBill.Create(new MonthlyBillInput(
            Guid.NewGuid(), "P102", 2026, 12, 2_500_000m, 50m, 50m, 3_500m, 5m, 5m, 20_000m, 100_000m));

        bill.ElectricCostVnd.Should().Be(0m);
        bill.WaterCostVnd.Should().Be(0m);
        bill.TotalAmountVnd.Should().Be(2_600_000m);
    }

    [Theory]
    [InlineData(150, 120, 10, 12)] // ElectricNew < ElectricOld (SPEC AC #3)
    [InlineData(100, 120, 20, 15)] // WaterNew < WaterOld
    public void Create_WithNewLessThanOld_ShouldThrowBillInvalidMeterReading(
        decimal elecOld,
        decimal elecNew,
        decimal waterOld,
        decimal waterNew)
    {
        Action act = () => MonthlyBill.Create(new MonthlyBillInput(
            Guid.NewGuid(), "P201", 2026, 12, 3_000_000m, elecOld, elecNew, 3_500m, waterOld, waterNew, 20_000m, 100_000m));

        var ex = act.Should().Throw<DomainException>().Which;
        ex.Code.Should().Be(ErrorCodes.BillInvalidMeterReading);
        ex.HttpStatusCode.Should().Be(400);
    }

    [Fact]
    public void CreateMonthlyBillRequestValidator_ShouldMapMeterErrorCode()
    {
        var validator = new CreateMonthlyBillRequestValidator();
        var invalidElectric = new CreateMonthlyBillRequest(2026, 12, 150m, 120m, 10m, 12m, 20_000m);
        var result = validator.Validate(invalidElectric);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorCode == ErrorCodes.BillInvalidMeterReading);

        var invalidMonth = new CreateMonthlyBillRequest(2026, 13, 100m, 120m, 10m, 12m, 20_000m);
        validator.Validate(invalidMonth).IsValid.Should().BeFalse();
    }
}
