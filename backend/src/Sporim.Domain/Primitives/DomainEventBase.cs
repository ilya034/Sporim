namespace Sporim.Domain.Primitives;

public abstract record DomainEventBase(DateTimeOffset OccurredAtUtc) : IDomainEvent
{
    public Guid DomainEventId { get; init; } = Guid.NewGuid();
    public DateTimeOffset OccurredAtUtc { get; init; } = OccurredAtUtc.ToUniversalTime();
}
