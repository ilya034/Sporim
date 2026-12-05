using Sporim.Domain.Primitives;

namespace Sporim.Domain.Resolution;

public sealed record EventResolvedDomainEvent(
    EventId EventId,
    ResolutionId ResolutionId,
    OutcomeId WinningOutcomeId,
    UserId ResolvedBy,
    DateTimeOffset OccurredAtUtc) : DomainEventBase(OccurredAtUtc);
