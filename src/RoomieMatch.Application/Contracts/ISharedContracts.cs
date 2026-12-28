namespace RoomieMatch.Application.Contracts;

/// <summary>
/// Frozen M0 contract: resolves authenticated caller strictly from ClaimsPrincipal (anti-IDOR).
/// </summary>
public interface ICurrentUserService
{
    Guid? UserId { get; }
    string? Role { get; }
    bool IsAuthenticated { get; }
}

/// <summary>
/// Minimal public room projection used by Dev 1 (Dual-Profile & back-side of swipe card)
/// without depending on Dev 2's concrete Listings implementation.
/// </summary>
public sealed record RoomSummaryDto(
    Guid RoomId,
    string RoomCode,
    string BoardingHouseName,
    string AreaName,
    decimal MonthlyRentVnd,
    decimal AreaSqm,
    bool IsBlueTickVerified,
    string? WalkthroughVideoUrl);

/// <summary>
/// Frozen M0 contract owned by Dev 2; stubbed until Listings module merges.
/// </summary>
public interface IRoomReadService
{
    Task<RoomSummaryDto?> GetPublicRoomSummaryAsync(Guid roomId, CancellationToken cancellationToken);
}

/// <summary>
/// Frozen M0 contract owned by Dev 3; prevents landlord from deleting/occupying a room with active escrow.
/// </summary>
public interface IRoomReservationGuard
{
    Task<bool> HasActiveEscrowAsync(Guid roomId, CancellationToken cancellationToken);
}
