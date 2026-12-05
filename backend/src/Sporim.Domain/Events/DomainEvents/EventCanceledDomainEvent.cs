using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Domain.Events.DomainEvents;

public sealed record EventCanceledDomainEvent(
    EventId EventId,
    string Reason,
    DateTimeOffset OccurredAtUtc) : DomainEventBase(OccurredAtUtc);
