using RoomieMatch.Domain.Common;

namespace RoomieMatch.Domain.Listings;

/// <summary>
/// Preliminary fire-safety checklist recorded by landlord or field verifier.
/// </summary>
public sealed record SafetyChecklist(
    bool HasFireExtinguisher,
    bool HasSecondExit,
    bool HasFingerprintLock,
    bool HasSafeEvChargingArea);

public sealed class BoardingHouse : EntityBase
{
    private readonly List<Room> _rooms = [];

    private BoardingHouse()
    {
    }

    public Guid LandlordId { get; init; }
    public string Name { get; private set; } = string.Empty;
    public HoaLacArea Area { get; private set; }
    public string AddressDetail { get; private set; } = string.Empty;
    public decimal DistanceToFptKm { get; private set; }

    // EARS[SAAS-003]: Preliminary safety checklist flags (never claim legal PCCC certification).
    public bool HasFireExtinguisher { get; private set; }
    public bool HasSecondExit { get; private set; }
    public bool HasFingerprintLock { get; private set; }
    public bool HasSafeEvChargingArea { get; private set; }

    public IReadOnlyCollection<Room> Rooms => _rooms.AsReadOnly();

    public static BoardingHouse Create(
        Guid landlordId,
        string name,
        HoaLacArea area,
        string addressDetail,
        decimal distanceToFptKm,
        SafetyChecklist checklist)
    {
        if (landlordId == Guid.Empty)
        {
            throw new DomainException(ErrorCodes.ValidationError, "LandlordId không hợp lệ.");
        }

        ValidateDetails(name, area, addressDetail, distanceToFptKm);

        var house = new BoardingHouse
        {
            LandlordId = landlordId,
            Name = name.Trim(),
            Area = area,
            AddressDetail = addressDetail.Trim(),
            DistanceToFptKm = distanceToFptKm
        };

        house.ApplyChecklist(checklist);
        return house;
    }

    public void UpdateDetails(
        string name,
        HoaLacArea area,
        string addressDetail,
        decimal distanceToFptKm)
    {
        ValidateDetails(name, area, addressDetail, distanceToFptKm);

        Name = name.Trim();
        Area = area;
        AddressDetail = addressDetail.Trim();
        DistanceToFptKm = distanceToFptKm;
        Touch();
    }

    // EARS[SAAS-003]: Update preliminary safety checklist flags.
    public void UpdateSafetyChecklist(SafetyChecklist checklist)
    {
        ApplyChecklist(checklist);
        Touch();
    }

    // EARS[SAAS-006]: Reject mutations from landlords who do not own this boarding house.
    public void EnsureOwner(Guid callerUserId)
    {
        if (callerUserId != LandlordId)
        {
            throw new DomainException(
                ErrorCodes.RoomForbiddenOwner,
                "Bạn không có quyền thao tác trên khu trọ của chủ nhà khác.",
                403);
        }
    }

    private void ApplyChecklist(SafetyChecklist checklist)
    {
        HasFireExtinguisher = checklist.HasFireExtinguisher;
        HasSecondExit = checklist.HasSecondExit;
        HasFingerprintLock = checklist.HasFingerprintLock;
        HasSafeEvChargingArea = checklist.HasSafeEvChargingArea;
    }

    private static void ValidateDetails(
        string name,
        HoaLacArea area,
        string addressDetail,
        decimal distanceToFptKm)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > ListingConstants.MaxBoardingHouseNameLength)
        {
            throw new DomainException(ErrorCodes.ValidationError, "Tên khu trọ không hợp lệ.");
        }

        if (!Enum.IsDefined(area))
        {
            throw new DomainException(ErrorCodes.ValidationError, "Khu vực Hòa Lạc không hợp lệ.");
        }

        if (string.IsNullOrWhiteSpace(addressDetail) || addressDetail.Trim().Length > ListingConstants.MaxAddressDetailLength)
        {
            throw new DomainException(ErrorCodes.ValidationError, "Địa chỉ chi tiết không hợp lệ.");
        }

        if (distanceToFptKm < 0m || distanceToFptKm > 50m)
        {
            throw new DomainException(ErrorCodes.ValidationError, "Khoảng cách tới ĐH FPT phải nằm trong khoảng 0 đến 50 km.");
        }
    }
}
