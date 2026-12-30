using FluentAssertions;
using RoomieMatch.Application.Listings;
using RoomieMatch.Domain.Listings;

namespace RoomieMatch.UnitTests.Listings;

public sealed class ListingsValidatorTests
{
    [Fact]
    public void RoomSearchQueryValidator_ShouldRejectPageSizeAbove50()
    {
        var validator = new RoomSearchQueryValidator();
        var result = validator.Validate(new RoomSearchQuery(Page: 1, PageSize: 51));

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void RoomSearchQueryValidator_ShouldRejectMaxPriceLowerThanMinPrice()
    {
        var validator = new RoomSearchQueryValidator();
        var result = validator.Validate(new RoomSearchQuery(MinPrice: 4_000_000m, MaxPrice: 2_000_000m));

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void RoomSearchQueryValidator_ShouldAcceptValidFilter()
    {
        var validator = new RoomSearchQueryValidator();
        var result = validator.Validate(new RoomSearchQuery(
            Area: HoaLacArea.TanXa,
            MinPrice: 2_000_000m,
            MaxPrice: 4_500_000m,
            HasAc: true,
            HasWaterHeater: true,
            BlueTickOnly: true,
            Page: 1,
            PageSize: 50));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void CreateBoardingHouseRequestValidator_ShouldValidateRangeAndRequiredFields()
    {
        var validator = new CreateBoardingHouseRequestValidator();
        var invalid = new CreateBoardingHouseRequest(
            "", HoaLacArea.TanXa, "", 100m, new SafetyChecklistDto(true, false, true, false));

        validator.Validate(invalid).IsValid.Should().BeFalse();

        var valid = new CreateBoardingHouseRequest(
            "Trọ Hòa Lạc", HoaLacArea.ThachHoa, "Thôn 1", 1.5m, new SafetyChecklistDto(true, true, true, true));

        validator.Validate(valid).IsValid.Should().BeTrue();
    }

    [Fact]
    public void ActivateVipRequestValidator_ShouldRejectNonPositiveDays()
    {
        var validator = new ActivateVipRequestValidator();
        validator.Validate(new ActivateVipRequest(0)).IsValid.Should().BeFalse();
        validator.Validate(new ActivateVipRequest(30)).IsValid.Should().BeTrue();
    }
}
