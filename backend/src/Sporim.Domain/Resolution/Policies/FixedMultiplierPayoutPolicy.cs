using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Predictions;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Domain.Resolution.Policies;

/// <summary>
///     Альтернативная политика с фиксированным коэффициентом выплаты (используется в Mock API / спецрежимах).
/// </summary>
public sealed class FixedMultiplierPayoutPolicy : IPayoutPolicy
{
    public const decimal DefaultMultiplier = 1.8m;

    public FixedMultiplierPayoutPolicy(decimal multiplier = DefaultMultiplier)
    {
        if (multiplier <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(multiplier), "Множитель выплаты должен быть положительным.");
        }

        Multiplier = multiplier;
    }

    public decimal Multiplier { get; }

    public IReadOnlyDictionary<PredictionId, Points> CalculatePayouts(
        IReadOnlyCollection<Prediction> predictions,
        OutcomeId winningOutcomeId)
    {
        ArgumentNullException.ThrowIfNull(predictions);

        var payouts = new Dictionary<PredictionId, Points>(predictions.Count);
        foreach (var prediction in predictions)
        {
            if (prediction.OutcomeId != winningOutcomeId || prediction.StakeAmount.IsZero)
            {
                payouts[prediction.Id] = Points.Zero;
                continue;
            }

            var rawPayout = Math.Round(
                prediction.StakeAmount.Value * Multiplier,
                MidpointRounding.AwayFromZero);

            payouts[prediction.Id] = Points.FromTrusted(checked((long)rawPayout));
        }

        return payouts;
    }
}
