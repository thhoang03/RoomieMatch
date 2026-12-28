namespace RoomieMatch.Domain.Common;

/// <summary>
/// Standardized error codes mapped directly from the 4 locked SPECs.
/// </summary>
public static class ErrorCodes
{
    // General
    public const string ValidationError = "VALIDATION_ERROR";
    public const string NotFound = "RESOURCE_NOT_FOUND";
    public const string Forbidden = "FORBIDDEN";

    // Auth & Dual-Profile (feat-auth-dual-profile)
    public const string DualProfileRoomRequired = "DUAL_PROFILE_ROOM_REQUIRED";
    public const string AuthInvalidCredentials = "AUTH_INVALID_CREDENTIALS";
    public const string AuthEmailExists = "AUTH_EMAIL_EXISTS";
    public const string AuthAccountLocked = "AUTH_ACCOUNT_LOCKED";

    // Matching (feat-matching-engine)
    public const string MatchSelfSwipe = "MATCH_SELF_SWIPE";
    public const string MatchProfileIncomplete = "MATCH_PROFILE_INCOMPLETE";
    public const string MatchTargetNotFound = "MATCH_TARGET_NOT_FOUND";
    public const string MatchAlreadySwiped = "MATCH_ALREADY_SWIPED";

    // Landlord SaaS & Listings (feat-landlord-saas-listings)
    public const string RoomMissingTransparentFees = "ROOM_MISSING_TRANSPARENT_FEES";
    public const string BillInvalidMeterReading = "BILL_INVALID_METER_READING";
    public const string RoomForbiddenOwner = "ROOM_FORBIDDEN_OWNER";
    public const string RoomActiveEscrowExists = "ROOM_ACTIVE_ESCROW_EXISTS";

    // Escrow & E-Contract (feat-escrow-econtract)
    public const string EscrowInvalidTransition = "ESCROW_INVALID_TRANSITION";
    public const string ContractForbiddenSigner = "CONTRACT_FORBIDDEN_SIGNER";
    public const string RoomNotVacant = "ROOM_NOT_VACANT";
    public const string EscrowDeadlineExpired = "ESCROW_DEADLINE_EXPIRED";
}
