using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Domain.Events.DomainEvents;

public sealed record EventAcceptanceClosedDomainEvent(
    EventId EventId,
    DateTimeOffset OccurredAtUtc) : DomainEventBase(OccurredAtUtc);
