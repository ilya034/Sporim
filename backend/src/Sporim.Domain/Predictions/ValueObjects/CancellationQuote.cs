using Sporim.Domain.IdentityWallet.ValueObjects;

namespace Sporim.Domain.Predictions.ValueObjects;

public sealed record CancellationQuote(
    decimal Coefficient,
    int DeductionPercent,
    Points RefundAmount);
