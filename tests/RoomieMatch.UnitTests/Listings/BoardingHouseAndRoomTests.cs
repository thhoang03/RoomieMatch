using FluentAssertions;
using RoomieMatch.Domain.Common;
using RoomieMatch.Domain.Listings;

namespace RoomieMatch.UnitTests.Listings;

public sealed class BoardingHouseAndRoomTests
{
    private static readonly Guid LandlordA = Guid.NewGuid();
    private static readonly Guid LandlordB = Guid.NewGuid();

    private static SafetyChecklist DefaultChecklist() =>
        new(HasFireExtinguisher: true, HasSecondExit: true, HasFingerprintLock: true, HasSafeEvChargingArea: false);

    private static RoomSpecs ValidSpecs(string code = "P201", string? videoUrl = "https://cdn.example/p201.mp4") =>
        new(
            RoomCode: code,
            AreaSqm: 24m,
            MonthlyRentVnd: 3_200_000m,
            DepositAmountVnd: 3_200_000m,
            ElectricityRatePerKwh: 3_500m,
            WaterFeeDescription: "100.000đ/người",
            ServiceFeeVnd: 150_000m,
            HasAc: true,
            HasWaterHeater: true,
            WalkthroughVideoUrl: videoUrl);

    [Fact]
    public void SafetyDisclaimer_ShouldMatchExactEarsSaas003Wording()
    {
        // EARS[SAAS-003]
        ListingConstants.SafetyDisclaimer.Should().Be("Thông tin an toàn sơ bộ do chủ trọ/CTV ghi nhận");
        ListingConstants.SafetyDisclaimer.ToLowerInvariant().Should().NotContain("đạt chuẩn pccc pháp lý");
    }

    [Fact]
    public void BoardingHouse_EnsureOwner_ShouldThrowForbiddenForDifferentLandlord()
    {
        var house = BoardingHouse.Create(
            LandlordA, "Nhà trọ FPT Xanh", HoaLacArea.TanXa, "Thôn 3, Tân Xã", 1.2m, DefaultChecklist());

        house.Invoking(h => h.EnsureOwner(LandlordA)).Should().NotThrow();

        var ex = house.Invoking(h => h.EnsureOwner(LandlordB))
            .Should().Throw<DomainException>().Which;
        ex.Code.Should().Be(ErrorCodes.RoomForbiddenOwner);
        ex.HttpStatusCode.Should().Be(403);
    }

    [Fact]
    public void BoardingHouse_Create_ShouldRejectInvalidInputs()
    {
        Action emptyLandlord = () => BoardingHouse.Create(
            Guid.Empty, "Test", HoaLacArea.ThachHoa, "Address", 1m, DefaultChecklist());
        emptyLandlord.Should().Throw<DomainException>().Which.Code.Should().Be(ErrorCodes.ValidationError);

        Action farDistance = () => BoardingHouse.Create(
            LandlordA, "Test", HoaLacArea.BinhYen, "Address", 51m, DefaultChecklist());
        farDistance.Should().Throw<DomainException>().Which.Code.Should().Be(ErrorCodes.ValidationError);

        Action emptyName = () => BoardingHouse.Create(
            LandlordA, "   ", HoaLacArea.PhuHuu, "Address", 2m, DefaultChecklist());
        emptyName.Should().Throw<DomainException>().Which.Code.Should().Be(ErrorCodes.ValidationError);
    }

    [Fact]
    public void Room_PublishToMarketplace_ShouldSucceedWhenComplete()
    {
        // EARS[SAAS-001]
        var room = Room.Create(Guid.NewGuid(), ValidSpecs());
        room.PublishToMarketplace();

        room.IsPublishedToMarketplace.Should().BeTrue();
        room.Status.Should().Be(RoomStatus.Vacant);
    }

    [Theory]
    [InlineData(0, 3_500, "100k/người", 24, "https://cdn/v.mp4")]
    [InlineData(3_000_000, 0, "100k/người", 24, "https://cdn/v.mp4")]
    [InlineData(3_000_000, 3_500, "", 24, "https://cdn/v.mp4")]
    [InlineData(3_000_000, 3_500, "100k/người", 0, "https://cdn/v.mp4")]
    [InlineData(3_000_000, 3_500, "100k/người", 24, null)]
    public void Room_PublishToMarketplace_ShouldThrowMissingTransparentFees(
        decimal rent,
        decimal electricity,
        string waterFee,
        decimal area,
        string? videoUrl)
    {
        var specs = new RoomSpecs("P202", area, rent, 1_000_000m, electricity, waterFee, 100_000m, true, false, videoUrl);
        var room = Room.Create(Guid.NewGuid(), specs);

        var ex = room.Invoking(r => r.PublishToMarketplace())
            .Should().Throw<DomainException>().Which;

        ex.Code.Should().Be(ErrorCodes.RoomMissingTransparentFees);
        ex.HttpStatusCode.Should().Be(400);
    }

    [Theory]
    [InlineData(RoomStatus.Reserved)]
    [InlineData(RoomStatus.Occupied)]
    [InlineData(RoomStatus.Maintenance)]
    public void Room_ChangeStatusAwayFromVacant_ShouldAutoUnpublish(RoomStatus nextStatus)
    {
        // EARS[SAAS-002]
        var room = Room.Create(Guid.NewGuid(), ValidSpecs());
        room.PublishToMarketplace();
        room.IsPublishedToMarketplace.Should().BeTrue();

        room.ChangeStatus(nextStatus);

        room.Status.Should().Be(nextStatus);
        room.IsPublishedToMarketplace.Should().BeFalse();
    }

    [Fact]
    public void Room_PublishWhenOccupied_ShouldThrowRoomNotVacant()
    {
        var room = Room.Create(Guid.NewGuid(), ValidSpecs());
        room.ChangeStatus(RoomStatus.Occupied);

        var ex = room.Invoking(r => r.PublishToMarketplace())
            .Should().Throw<DomainException>().Which;

        ex.Code.Should().Be(ErrorCodes.RoomNotVacant);
        ex.HttpStatusCode.Should().Be(409);
    }

    [Fact]
    public void Room_RemoveLastMedia_ShouldUnpublishRoom()
    {
        var room = Room.Create(Guid.NewGuid(), ValidSpecs(videoUrl: null));
        var media = room.AddMedia(RoomMediaType.Image, "/uploads/rooms/a.jpg", "a.jpg", "image/jpeg", 1024);
        room.PublishToMarketplace();

        room.RemoveMedia(media.Id);

        room.IsPublishedToMarketplace.Should().BeFalse();
        room.MediaItems.Should().BeEmpty();
    }

    [Fact]
    public void Room_VerifyBlueTickAndVipBoost_ShouldUpdateExpectedState()
    {
        var room = Room.Create(Guid.NewGuid(), ValidSpecs());
        var now = new DateTimeOffset(2026, 12, 30, 8, 0, 0, TimeSpan.Zero);

        room.VerifyBlueTick(now);
        room.IsBlueTickVerified.Should().BeTrue();
        room.SafetyInspectedAtUtc.Should().Be(now);

        room.ActivateVipBoost(now);
        room.IsVipBoostActive(now.AddDays(10)).Should().BeTrue();
        room.IsVipBoostActive(now.AddDays(31)).Should().BeFalse();

        // Extending active VIP adds onto existing expiry.
        room.ActivateVipBoost(now.AddDays(10), 30);
        room.VipBoostExpiresAtUtc.Should().Be(now.AddDays(60));
    }

    [Theory]
    [InlineData(RoomMediaType.Image, ListingConstants.MaxImageSizeBytes + 1)]
    [InlineData(RoomMediaType.WalkthroughVideo, ListingConstants.MaxVideoSizeBytes + 1)]
    [InlineData(RoomMediaType.Image, 0)]
    public void RoomMedia_Create_ShouldRejectInvalidSize(RoomMediaType mediaType, long sizeBytes)
    {
        Action act = () => RoomMedia.Create(
            Guid.NewGuid(), mediaType, "/uploads/rooms/x.bin", "x.bin", "image/jpeg", sizeBytes);

        act.Should().Throw<DomainException>().Which.Code.Should().Be(ErrorCodes.ValidationError);
    }

    [Theory]
    [InlineData(HoaLacArea.TanXa, "Tân Xã")]
    [InlineData(HoaLacArea.ThachHoa, "Thạch Hòa")]
    [InlineData(HoaLacArea.PhuHuu, "Phú Hữu")]
    [InlineData(HoaLacArea.BinhYen, "Bình Yên")]
    public void HoaLacArea_ToDisplayName_ShouldReturnVietnameseName(HoaLacArea area, string expected)
    {
        area.ToDisplayName().Should().Be(expected);
    }
}
