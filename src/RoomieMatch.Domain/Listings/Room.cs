using RoomieMatch.Domain.Common;

namespace RoomieMatch.Domain.Listings;

public sealed record RoomSpecs(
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

public sealed class Room : EntityBase
{
    private readonly List<RoomMedia> _mediaItems = [];

    private Room()
    {
    }

    public Guid BoardingHouseId { get; init; }
    public BoardingHouse? BoardingHouse { get; private set; }
    public string RoomCode { get; private set; } = string.Empty;
    public RoomStatus Status { get; private set; } = RoomStatus.Vacant;
    public bool IsPublishedToMarketplace { get; private set; }
    public decimal AreaSqm { get; private set; }
    public decimal MonthlyRentVnd { get; private set; }
    public decimal DepositAmountVnd { get; private set; }
    public decimal ElectricityRatePerKwh { get; private set; }
    public string WaterFeeDescription { get; private set; } = string.Empty;
    public decimal ServiceFeeVnd { get; private set; }
    public bool HasAc { get; private set; }
    public bool HasWaterHeater { get; private set; }
    public string? WalkthroughVideoUrl { get; private set; }
    public bool IsBlueTickVerified { get; private set; }
    public DateTimeOffset? SafetyInspectedAtUtc { get; private set; }
    public DateTimeOffset? VipBoostExpiresAtUtc { get; private set; }

    public IReadOnlyCollection<RoomMedia> MediaItems => _mediaItems.AsReadOnly();

    public static Room Create(Guid boardingHouseId, RoomSpecs specs)
    {
        if (boardingHouseId == Guid.Empty)
        {
            throw new DomainException(ErrorCodes.ValidationError, "BoardingHouseId không hợp lệ.");
        }

        ValidateRoomCode(specs.RoomCode);
        ValidateNonNegativeValues(specs);

        var room = new Room
        {
            BoardingHouseId = boardingHouseId,
            Status = RoomStatus.Vacant,
            IsPublishedToMarketplace = false
        };

        room.ApplySpecs(specs);
        return room;
    }

    public void UpdateDetails(RoomSpecs specs)
    {
        ValidateRoomCode(specs.RoomCode);
        ValidateNonNegativeValues(specs);

        ApplySpecs(specs);

        // EARS[SAAS-001]: Keep published listings compliant with transparent fee rules.
        if (IsPublishedToMarketplace)
        {
            EnsureTransparentFeesAndMedia();
        }

        Touch();
    }

    // EARS[SAAS-001]: Enforce transparent fees, room area, and at least one media before publishing.
    public void PublishToMarketplace()
    {
        if (Status != RoomStatus.Vacant)
        {
            throw new DomainException(
                ErrorCodes.RoomNotVacant,
                "Chỉ có thể đẩy tin công khai cho phòng đang ở trạng thái trống (Vacant).",
                409);
        }

        EnsureTransparentFeesAndMedia();
        IsPublishedToMarketplace = true;
        Touch();
    }

    public void UnpublishFromMarketplace()
    {
        IsPublishedToMarketplace = false;
        Touch();
    }

    // EARS[SAAS-002]: Leaving Vacant automatically unpublishes the room atomically in the same transaction.
    public void ChangeStatus(RoomStatus newStatus)
    {
        if (!Enum.IsDefined(newStatus))
        {
            throw new DomainException(ErrorCodes.ValidationError, "Trạng thái phòng không hợp lệ.");
        }

        Status = newStatus;
        if (newStatus != RoomStatus.Vacant)
        {
            IsPublishedToMarketplace = false;
        }

        Touch();
    }

    public RoomMedia AddMedia(
        RoomMediaType mediaType,
        string url,
        string originalFileName,
        string contentType,
        long sizeBytes,
        int displayOrder = 0)
    {
        var media = RoomMedia.Create(Id, mediaType, url, originalFileName, contentType, sizeBytes, displayOrder);
        _mediaItems.Add(media);

        if (mediaType == RoomMediaType.WalkthroughVideo)
        {
            WalkthroughVideoUrl = media.Url;
        }

        Touch();
        return media;
    }

    public void RemoveMedia(Guid mediaId)
    {
        var existing = _mediaItems.FirstOrDefault(m => m.Id == mediaId);
        if (existing is null)
        {
            throw new DomainException(ErrorCodes.NotFound, "Không tìm thấy tệp media.", 404);
        }

        _mediaItems.Remove(existing);

        if (existing.MediaType == RoomMediaType.WalkthroughVideo && WalkthroughVideoUrl == existing.Url)
        {
            WalkthroughVideoUrl = _mediaItems
                .Where(m => m.MediaType == RoomMediaType.WalkthroughVideo)
                .Select(m => m.Url)
                .FirstOrDefault();
        }

        if (IsPublishedToMarketplace && !HasAnyMedia())
        {
            IsPublishedToMarketplace = false;
        }

        Touch();
    }

    public void VerifyBlueTick(DateTimeOffset inspectedAtUtc)
    {
        IsBlueTickVerified = true;
        SafetyInspectedAtUtc = inspectedAtUtc;
        Touch();
    }

    public void ActivateVipBoost(DateTimeOffset nowUtc, int durationDays = ListingConstants.VipBoostDurationDays)
    {
        if (durationDays <= 0)
        {
            throw new DomainException(ErrorCodes.ValidationError, "Số ngày gói VIP phải lớn hơn 0.");
        }

        var baseline = VipBoostExpiresAtUtc.HasValue && VipBoostExpiresAtUtc.Value > nowUtc
            ? VipBoostExpiresAtUtc.Value
            : nowUtc;

        VipBoostExpiresAtUtc = baseline.AddDays(durationDays);
        Touch();
    }

    public bool IsVipBoostActive(DateTimeOffset nowUtc) =>
        VipBoostExpiresAtUtc.HasValue && VipBoostExpiresAtUtc.Value > nowUtc;

    private bool HasAnyMedia() =>
        _mediaItems.Count > 0 || !string.IsNullOrWhiteSpace(WalkthroughVideoUrl);

    private void ApplySpecs(RoomSpecs specs)
    {
        RoomCode = specs.RoomCode.Trim().ToUpperInvariant();
        AreaSqm = specs.AreaSqm;
        MonthlyRentVnd = specs.MonthlyRentVnd;
        DepositAmountVnd = specs.DepositAmountVnd;
        ElectricityRatePerKwh = specs.ElectricityRatePerKwh;
        WaterFeeDescription = specs.WaterFeeDescription?.Trim() ?? string.Empty;
        ServiceFeeVnd = specs.ServiceFeeVnd;
        HasAc = specs.HasAc;
        HasWaterHeater = specs.HasWaterHeater;

        if (!string.IsNullOrWhiteSpace(specs.WalkthroughVideoUrl))
        {
            WalkthroughVideoUrl = specs.WalkthroughVideoUrl.Trim();
        }
    }

    private void EnsureTransparentFeesAndMedia()
    {
        var missingFees =
            AreaSqm <= 0m
            || MonthlyRentVnd <= 0m
            || DepositAmountVnd < 0m
            || ElectricityRatePerKwh <= 0m
            || string.IsNullOrWhiteSpace(WaterFeeDescription)
            || ServiceFeeVnd < 0m;

        if (missingFees || !HasAnyMedia())
        {
            throw new DomainException(
                ErrorCodes.RoomMissingTransparentFees,
                "Tin đăng công khai bắt buộc đủ diện tích, giá thuê, tiền cọc, giá điện/nước, phí dịch vụ và ít nhất 1 ảnh hoặc video walkthrough 15s.",
                400);
        }
    }

    private static void ValidateRoomCode(string roomCode)
    {
        if (string.IsNullOrWhiteSpace(roomCode) || roomCode.Trim().Length > ListingConstants.MaxRoomCodeLength)
        {
            throw new DomainException(ErrorCodes.ValidationError, "Mã phòng không hợp lệ.");
        }
    }

    private static void ValidateNonNegativeValues(RoomSpecs specs)
    {
        if (specs.AreaSqm < 0m
            || specs.MonthlyRentVnd < 0m
            || specs.DepositAmountVnd < 0m
            || specs.ElectricityRatePerKwh < 0m
            || specs.ServiceFeeVnd < 0m)
        {
            throw new DomainException(ErrorCodes.ValidationError, "Diện tích và các khoản chi phí không được âm.");
        }

        if (specs.WaterFeeDescription?.Trim().Length > ListingConstants.MaxWaterFeeDescriptionLength)
        {
            throw new DomainException(ErrorCodes.ValidationError, "Mô tả phí nước quá dài.");
        }

        if (specs.WalkthroughVideoUrl?.Trim().Length > ListingConstants.MaxUrlLength)
        {
            throw new DomainException(ErrorCodes.ValidationError, "URL video walkthrough quá dài.");
        }
    }
}
