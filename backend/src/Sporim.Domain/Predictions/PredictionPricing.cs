using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Predictions.ValueObjects;

namespace Sporim.Domain.Predictions;

public static class PredictionPricing
{
    public const decimal DefaultCoefficient = 1.8m;
    public const decimal MinConsensusPercentForCoefficient = 5m;

    public static decimal CalculateOutcomeCoefficient(double? consensusPercent, int outcomesCount)
    {
        if (outcomesCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(outcomesCount), "Количество исходов должно быть положительным.");
        }

        var effectivePercent = (decimal?)consensusPercent ?? 100m / outcomesCount;
        var denominator = Math.Max(MinConsensusPercentForCoefficient, effectivePercent);
        return Math.Round(100m / denominator, 2, MidpointRounding.AwayFromZero);
    }

    public static CancellationQuote QuoteCancellation(Points stake, decimal coefficient)
    {
        if (coefficient <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(coefficient), "Коэффициент ставки должен быть положительным.");
        }

        var deductionPercent = coefficient switch
        {
            <= 1.5m => 20,
            < 2m => 30,
            _ => 50
        };

        var refund = (long)decimal.Floor(stake.Value * (100 - deductionPercent) / 100m);
        return new CancellationQuote(coefficient, deductionPercent, Points.FromTrusted(refund));
    }
}
