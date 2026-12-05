using Sporim.Domain.IdentityWallet;
using Sporim.Domain.Primitives;

namespace Sporim.Domain.Predictions;

public sealed record PredictionCreatedDomainEvent(
    PredictionId PredictionId,
    ShortCode ShortCode,
    UserId UserId,
    EventId EventId,
    OutcomeId OutcomeId,
    Points StakeAmount,
    DateTimeOffset OccurredAtUtc) : DomainEventBase(OccurredAtUtc);
