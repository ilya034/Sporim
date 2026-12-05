using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Domain.Events.DomainEvents;

public sealed record EventRejectedDomainEvent(
    EventId EventId,
    string ModeratorComment,
    DateTimeOffset OccurredAtUtc) : DomainEventBase(OccurredAtUtc);
