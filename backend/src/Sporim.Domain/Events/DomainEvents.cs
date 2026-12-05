using Sporim.Domain.Primitives;

namespace Sporim.Domain.Events;

public sealed record EventPublishedDomainEvent(
    EventId EventId,
    DateTimeOffset AcceptUntilUtc,
    DateTimeOffset OccurredAtUtc) : DomainEventBase(OccurredAtUtc);

public sealed record EventAcceptanceClosedDomainEvent(
    EventId EventId,
    DateTimeOffset OccurredAtUtc) : DomainEventBase(OccurredAtUtc);

public sealed record EventRejectedDomainEvent(
    EventId EventId,
    string ModeratorComment,
    DateTimeOffset OccurredAtUtc) : DomainEventBase(OccurredAtUtc);

public sealed record EventCanceledDomainEvent(
    EventId EventId,
    string Reason,
    DateTimeOffset OccurredAtUtc) : DomainEventBase(OccurredAtUtc);
