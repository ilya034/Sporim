namespace Sporim.Domain.Primitives;

public interface IDomainEvent
{
    Guid DomainEventId { get; }
    DateTimeOffset OccurredAtUtc { get; }
}
