using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Domain.Events.DomainEvents;

public sealed record EventPublishedDomainEvent(
    EventId EventId,
    DateTimeOffset AcceptUntilUtc,
    DateTimeOffset OccurredAtUtc) : DomainEventBase(OccurredAtUtc);
