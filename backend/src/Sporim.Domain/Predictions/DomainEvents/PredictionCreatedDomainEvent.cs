using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Predictions.ValueObjects;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Domain.Predictions.DomainEvents;

public sealed record PredictionCreatedDomainEvent(
    PredictionId PredictionId,
    ShortCode ShortCode,
    UserId UserId,
    EventId EventId,
    OutcomeId OutcomeId,
    Points StakeAmount,
    DateTimeOffset OccurredAtUtc) : DomainEventBase(OccurredAtUtc);
