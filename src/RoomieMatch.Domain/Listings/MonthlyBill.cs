using RoomieMatch.Domain.Common;

namespace RoomieMatch.Domain.Listings;

public sealed record MonthlyBillInput(
    Guid RoomId,
    string RoomCode,
    int BillingYear,
    int BillingMonth,
    decimal MonthlyRentVnd,
    decimal ElectricOld,
    decimal ElectricNew,
    decimal ElectricityRatePerKwh,
    decimal WaterOld,
    decimal WaterNew,
    decimal WaterRatePerUnitVnd,
    decimal ServiceFeeVnd);

public sealed class MonthlyBill : EntityBase
{
    private MonthlyBill()
    {
    }

    public Guid RoomId { get; init; }
    public int BillingYear { get; init; }
    public int BillingMonth { get; init; }
    public decimal MonthlyRentVnd { get; private set; }
    public decimal ElectricOld { get; private set; }
    public decimal ElectricNew { get; private set; }
    public decimal ElectricityRatePerKwh { get; private set; }
    public decimal ElectricCostVnd { get; private set; }
    public decimal WaterOld { get; private set; }
    public decimal WaterNew { get; private set; }
    public decimal WaterRatePerUnitVnd { get; private set; }
    public decimal WaterCostVnd { get; private set; }
    public decimal ServiceFeeVnd { get; private set; }
    public decimal TotalAmountVnd { get; private set; }
    public string ZaloMessageTemplate { get; private set; } = string.Empty;

    // EARS[SAAS-004]: Reject New < Old meter readings and compute total bill + Zalo copy template.
    public static MonthlyBill Create(MonthlyBillInput input)
    {
        ValidateInput(input);

        var electricCost = (input.ElectricNew - input.ElectricOld) * input.ElectricityRatePerKwh;
        var waterCost = (input.WaterNew - input.WaterOld) * input.WaterRatePerUnitVnd;
        var total = input.MonthlyRentVnd + electricCost + waterCost + input.ServiceFeeVnd;

        var bill = new MonthlyBill
        {
            RoomId = input.RoomId,
            BillingYear = input.BillingYear,
            BillingMonth = input.BillingMonth,
            MonthlyRentVnd = input.MonthlyRentVnd,
            ElectricOld = input.ElectricOld,
            ElectricNew = input.ElectricNew,
            ElectricityRatePerKwh = input.ElectricityRatePerKwh,
            ElectricCostVnd = electricCost,
            WaterOld = input.WaterOld,
            WaterNew = input.WaterNew,
            WaterRatePerUnitVnd = input.WaterRatePerUnitVnd,
            WaterCostVnd = waterCost,
            ServiceFeeVnd = input.ServiceFeeVnd,
            TotalAmountVnd = total
        };

        bill.ZaloMessageTemplate = BuildZaloMessage(input.RoomCode, bill);
        return bill;
    }

    private static void ValidateInput(MonthlyBillInput input)
    {
        if (input.RoomId == Guid.Empty)
        {
            throw new DomainException(ErrorCodes.ValidationError, "RoomId không hợp lệ.");
        }

        if (input.BillingMonth is < 1 or > 12 || input.BillingYear < 2024)
        {
            throw new DomainException(ErrorCodes.ValidationError, "Kỳ hóa đơn tháng/năm không hợp lệ.");
        }

        // EARS[SAAS-004]: Prevent invalid meter reading where new index is less than old index.
        if (input.ElectricNew < input.ElectricOld || input.WaterNew < input.WaterOld)
        {
            throw new DomainException(
                ErrorCodes.BillInvalidMeterReading,
                "Chỉ số điện hoặc nước mới không được nhỏ hơn chỉ số cũ.",
                400);
        }

        if (input.ElectricOld < 0m
            || input.WaterOld < 0m
            || input.MonthlyRentVnd < 0m
            || input.ElectricityRatePerKwh < 0m
            || input.WaterRatePerUnitVnd < 0m
            || input.ServiceFeeVnd < 0m)
        {
            throw new DomainException(ErrorCodes.ValidationError, "Đơn giá và chỉ số không được âm.");
        }
    }

    private static string BuildZaloMessage(string roomCode, MonthlyBill bill)
    {
        var code = string.IsNullOrWhiteSpace(roomCode) ? "N/A" : roomCode.Trim().ToUpperInvariant();
        return
            $"[HÓA ĐƠN PHÒNG {code} - THÁNG {bill.BillingMonth:D2}/{bill.BillingYear}]\n" +
            $"• Tiền phòng: {bill.MonthlyRentVnd:N0}đ\n" +
            $"• Điện ({bill.ElectricOld:0.##} → {bill.ElectricNew:0.##} = {bill.ElectricNew - bill.ElectricOld:0.##} kWh × {bill.ElectricityRatePerKwh:N0}đ): {bill.ElectricCostVnd:N0}đ\n" +
            $"• Nước ({bill.WaterOld:0.##} → {bill.WaterNew:0.##} = {bill.WaterNew - bill.WaterOld:0.##} × {bill.WaterRatePerUnitVnd:N0}đ): {bill.WaterCostVnd:N0}đ\n" +
            $"• Dịch vụ chung: {bill.ServiceFeeVnd:N0}đ\n" +
            $"=> TỔNG CỘNG: {bill.TotalAmountVnd:N0}đ";
    }
}
