using Sporim.Domain.IdentityWallet.ValueObjects;

namespace Sporim.Domain.Predictions;

public sealed record PredictionPlacementOutcome(
    Prediction Prediction,
    Points UpdatedBalance,
    bool IsDuplicateReplay);
