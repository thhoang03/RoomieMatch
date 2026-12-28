namespace RoomieMatch.Domain.Common;

public abstract class EntityBase
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public DateTimeOffset CreatedAtUtc { get; protected set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; protected set; } = DateTimeOffset.UtcNow;

    protected void Touch() => UpdatedAtUtc = DateTimeOffset.UtcNow;
}
