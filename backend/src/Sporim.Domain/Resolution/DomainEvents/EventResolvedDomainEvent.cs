using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Domain.Resolution.DomainEvents;

public sealed record EventResolvedDomainEvent(
    EventId EventId,
    ResolutionId ResolutionId,
    OutcomeId WinningOutcomeId,
    UserId ResolvedBy,
    DateTimeOffset OccurredAtUtc) : DomainEventBase(OccurredAtUtc);
