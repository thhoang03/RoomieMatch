using FluentValidation;
using Microsoft.EntityFrameworkCore;
using RoomieMatch.Application.Billing;
using RoomieMatch.Application.Contracts;
using RoomieMatch.Domain.Common;
using RoomieMatch.Domain.Listings;
using RoomieMatch.Infrastructure.Persistence;

namespace RoomieMatch.Infrastructure.Listings;

internal sealed class BillingService : IBillingService
{
    private readonly AppDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly IValidator<CreateMonthlyBillRequest> _validator;

    public BillingService(
        AppDbContext dbContext,
        ICurrentUserService currentUser,
        IValidator<CreateMonthlyBillRequest> validator)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _validator = validator;
    }

    // EARS[SAAS-004]: Validate meter readings, compute total bill, and generate Zalo copy template.
    public async Task<MonthlyBillDto> CreateBillAsync(
        Guid roomId,
        CreateMonthlyBillRequest request,
        CancellationToken cancellationToken)
    {
        ListingsMapping.ThrowIfInvalid(_validator, request);

        var room = await LoadOwnedRoomAsync(roomId, cancellationToken);
        var exists = await _dbContext.MonthlyBills.AnyAsync(
            b => b.RoomId == roomId
                 && b.BillingYear == request.BillingYear
                 && b.BillingMonth == request.BillingMonth,
            cancellationToken);

        if (exists)
        {
            throw new DomainException(
                ErrorCodes.ValidationError,
                $"Hóa đơn tháng {request.BillingMonth:D2}/{request.BillingYear} của phòng {room.RoomCode} đã tồn tại.",
                409);
        }

        var bill = MonthlyBill.Create(new MonthlyBillInput(
            room.Id,
            room.RoomCode,
            request.BillingYear,
            request.BillingMonth,
            room.MonthlyRentVnd,
            request.ElectricOld,
            request.ElectricNew,
            room.ElectricityRatePerKwh,
            request.WaterOld,
            request.WaterNew,
            request.WaterRatePerUnitVnd,
            room.ServiceFeeVnd));

        _dbContext.MonthlyBills.Add(bill);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return ListingsMapping.ToDto(bill);
    }

    public async Task<IReadOnlyList<MonthlyBillDto>> GetBillsForRoomAsync(
        Guid roomId,
        CancellationToken cancellationToken)
    {
        _ = await LoadOwnedRoomAsync(roomId, cancellationToken);
        var bills = await _dbContext.MonthlyBills
            .AsNoTracking()
            .Where(b => b.RoomId == roomId)
            .OrderByDescending(b => b.BillingYear)
            .ThenByDescending(b => b.BillingMonth)
            .ToListAsync(cancellationToken);

        return bills.Select(ListingsMapping.ToDto).ToList();
    }

    // EARS[SAAS-006]: Prevent IDOR on billing endpoints.
    private async Task<Room> LoadOwnedRoomAsync(Guid roomId, CancellationToken cancellationToken)
    {
        if (!_currentUser.UserId.HasValue || _currentUser.UserId.Value == Guid.Empty)
        {
            throw new DomainException(ErrorCodes.Forbidden, "Không xác định được danh tính chủ nhà.", 401);
        }

        var room = await _dbContext.Rooms
            .Include(r => r.BoardingHouse)
            .FirstOrDefaultAsync(r => r.Id == roomId, cancellationToken)
            ?? throw new DomainException(ErrorCodes.NotFound, "Không tìm thấy phòng.", 404);

        var house = room.BoardingHouse
            ?? throw new DomainException(ErrorCodes.NotFound, "Không tìm thấy khu trọ của phòng.", 404);

        house.EnsureOwner(_currentUser.UserId.Value);
        return room;
    }
}
