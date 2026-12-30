using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RoomieMatch.Application.Contracts;
using RoomieMatch.Domain.Listings;
using RoomieMatch.Infrastructure.Persistence;

namespace RoomieMatch.Web.Pages.Landlord;

public sealed record LandlordBoardingHouseOption(
    Guid Id,
    string Name,
    bool HasFireExtinguisher,
    bool HasSecondExit,
    bool HasFingerprintLock,
    bool HasSafeEvChargingArea);

public sealed record LandlordRoomRow(
    Guid Id,
    Guid BoardingHouseId,
    string BoardingHouseName,
    string RoomCode,
    decimal AreaSqm,
    decimal MonthlyRentVnd,
    decimal ElectricityRatePerKwh,
    decimal ServiceFeeVnd,
    RoomStatus Status,
    bool IsPublished,
    bool IsBlueTickVerified,
    bool IsVipBoosted,
    bool HasActiveEscrow,
    bool HasFireExtinguisher,
    bool HasSecondExit,
    bool HasFingerprintLock,
    bool HasSafeEvChargingArea);

public sealed class DashboardModel : PageModel
{
    private readonly AppDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly IRoomReservationGuard _reservationGuard;

    public DashboardModel(
        AppDbContext dbContext,
        ICurrentUserService currentUser,
        IRoomReservationGuard reservationGuard)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _reservationGuard = reservationGuard;
    }

    public bool IsAuthorizedLandlord { get; private set; }
    public int TotalRooms { get; private set; }
    public int VacantRooms { get; private set; }
    public int ReservedRooms { get; private set; }
    public decimal MonthlyRevenueVnd { get; private set; }
    public IReadOnlyList<LandlordRoomRow> Rooms { get; private set; } = [];
    public IReadOnlyList<LandlordBoardingHouseOption> BoardingHouses { get; private set; } = [];
    public string SafetyDisclaimer => ListingConstants.SafetyDisclaimer;

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        IsAuthorizedLandlord = _currentUser.IsAuthenticated
            && _currentUser.UserId.HasValue
            && string.Equals(_currentUser.Role, "Landlord", StringComparison.OrdinalIgnoreCase);

        if (!IsAuthorizedLandlord)
        {
            return;
        }

        var landlordId = _currentUser.UserId!.Value;
        var nowUtc = DateTimeOffset.UtcNow;

        var entities = await _dbContext.Rooms
            .AsNoTracking()
            .Include(r => r.BoardingHouse)
            .Where(r => r.BoardingHouse != null && r.BoardingHouse.LandlordId == landlordId)
            .ToListAsync(cancellationToken);

        var rows = new List<LandlordRoomRow>(entities.Count);
        foreach (var room in entities.OrderBy(r => r.RoomCode))
        {
            var hasEscrow = await _reservationGuard.HasActiveEscrowAsync(room.Id, cancellationToken);
            var h = room.BoardingHouse!;
            rows.Add(new LandlordRoomRow(
                room.Id, h.Id, h.Name, room.RoomCode, room.AreaSqm, room.MonthlyRentVnd,
                room.ElectricityRatePerKwh, room.ServiceFeeVnd, room.Status, room.IsPublishedToMarketplace,
                room.IsBlueTickVerified, room.IsVipBoostActive(nowUtc), hasEscrow,
                h.HasFireExtinguisher, h.HasSecondExit, h.HasFingerprintLock, h.HasSafeEvChargingArea));
        }

        var houses = await _dbContext.BoardingHouses
            .AsNoTracking()
            .Where(h => h.LandlordId == landlordId)
            .OrderBy(h => h.Name)
            .Select(h => new LandlordBoardingHouseOption(
                h.Id,
                h.Name,
                h.HasFireExtinguisher,
                h.HasSecondExit,
                h.HasFingerprintLock,
                h.HasSafeEvChargingArea))
            .ToListAsync(cancellationToken);

        BoardingHouses = houses;
        Rooms = rows;
        TotalRooms = rows.Count;
        VacantRooms = rows.Count(r => r.Status == RoomStatus.Vacant);
        ReservedRooms = rows.Count(r => r.Status == RoomStatus.Reserved || r.HasActiveEscrow);

        var roomIds = rows.Select(r => r.Id).ToList();
        MonthlyRevenueVnd = await _dbContext.MonthlyBills
            .AsNoTracking()
            .Where(b => roomIds.Contains(b.RoomId) && b.BillingYear == nowUtc.Year && b.BillingMonth == nowUtc.Month)
            .SumAsync(b => (decimal?)b.TotalAmountVnd, cancellationToken) ?? 0m;
    }
}
