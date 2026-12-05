namespace Sporim.Domain.Primitives;

public interface IDomainEvent
{
    Guid DomainEventId { get; }
    DateTimeOffset OccurredAtUtc { get; }
}

public abstract record DomainEventBase(DateTimeOffset OccurredAtUtc) : IDomainEvent
{
    public Guid DomainEventId { get; } = Guid.NewGuid();
}
