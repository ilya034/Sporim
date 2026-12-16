using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Predictions.ValueObjects;

namespace Sporim.Domain.Predictions;

public sealed record PredictionCancellationOutcome(
    Prediction Prediction,
    Points UpdatedBalance,
    CancellationQuote Quote,
    bool WasAlreadyCanceled);
