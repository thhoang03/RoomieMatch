using RoomieMatch.Application.Contracts;

namespace RoomieMatch.Infrastructure.Stubs;

/// <summary>
/// M0 stub allowing Dev 1 to develop Dual-Profile and swipe cards before Dev 2 finishes Listings.
/// Dev 2 replaces this registration inside AddListingsModule().
/// </summary>
internal sealed class StubRoomReadService : IRoomReadService
{
    public Task<RoomSummaryDto?> GetPublicRoomSummaryAsync(Guid roomId, CancellationToken cancellationToken) =>
        Task.FromResult<RoomSummaryDto?>(null);
}

/// <summary>
/// M0 stub allowing Dev 2 to enforce escrow checks before Dev 3 finishes Escrow.
/// Dev 3 replaces this registration inside AddEscrowModule().
/// </summary>
internal sealed class StubRoomReservationGuard : IRoomReservationGuard
{
    public Task<bool> HasActiveEscrowAsync(Guid roomId, CancellationToken cancellationToken) =>
        Task.FromResult(false);
}
