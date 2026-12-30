namespace RoomieMatch.Domain.Listings;

/// <summary>
/// Centralized business and safety constants for the Landlord SaaS & Listings module.
/// </summary>
public static class ListingConstants
{
    // EARS[SAAS-003]: Exact preliminary fire-safety disclaimer required on room details.
    public const string SafetyDisclaimer = "Thông tin an toàn sơ bộ do chủ trọ/CTV ghi nhận";

    public const int VipBoostDurationDays = 30;
    public const decimal BlueTickVerificationFeeVnd = 60_000m;
    public const decimal VipListingBoostFeeVnd = 80_000m;

    public const long MaxImageSizeBytes = 5L * 1024 * 1024;
    public const long MaxVideoSizeBytes = 30L * 1024 * 1024;

    public const int MaxRoomCodeLength = 30;
    public const int MaxBoardingHouseNameLength = 150;
    public const int MaxAddressDetailLength = 300;
    public const int MaxWaterFeeDescriptionLength = 200;
    public const int MaxUrlLength = 500;
}
