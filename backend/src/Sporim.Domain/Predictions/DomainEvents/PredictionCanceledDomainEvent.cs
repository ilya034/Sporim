using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Domain.Predictions.DomainEvents;

public sealed record PredictionCanceledDomainEvent(
    PredictionId PredictionId,
    UserId UserId,
    EventId EventId,
    Points RefundAmount,
    DateTimeOffset CanceledAtUtc) : DomainEventBase(CanceledAtUtc);
