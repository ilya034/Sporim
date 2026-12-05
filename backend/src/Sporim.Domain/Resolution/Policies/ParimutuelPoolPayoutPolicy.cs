using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Predictions;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Domain.Resolution.Policies;

/// <summary>
///     Пуловая модель выплат без маржи (Parimutuel): общий банк события распределяется
///     между победителями пропорционально их ставкам с точным сохранением суммы банка
///     по методу наибольших остатков Гамильтона.
/// </summary>
public sealed class ParimutuelPoolPayoutPolicy : IPayoutPolicy
{
    public IReadOnlyDictionary<PredictionId, Points> CalculatePayouts(
        IReadOnlyCollection<Prediction> predictions,
        OutcomeId winningOutcomeId)
    {
        ArgumentNullException.ThrowIfNull(predictions);

        var payouts = new Dictionary<PredictionId, Points>(predictions.Count);
        if (predictions.Count == 0)
        {
            return payouts;
        }

        Int128 totalPool = 0;
        Int128 winningPool = 0;

        foreach (var prediction in predictions)
        {
            payouts[prediction.Id] = Points.Zero;
            totalPool += prediction.StakeAmount.Value;

            if (prediction.OutcomeId == winningOutcomeId)
            {
                winningPool += prediction.StakeAmount.Value;
            }
        }

        if (totalPool == 0 || winningPool == 0)
        {
            return payouts;
        }

        var winnerShares = new List<(Prediction Prediction, long BasePayout, Int128 Remainder)>();
        Int128 distributed = 0;

        foreach (var prediction in predictions)
        {
            if (prediction.OutcomeId != winningOutcomeId || prediction.StakeAmount.IsZero)
            {
                continue;
            }

            var numerator = prediction.StakeAmount.Value * totalPool;
            var basePayout = checked((long)(numerator / winningPool));
            var remainder = numerator % winningPool;

            winnerShares.Add((prediction, basePayout, remainder));
            distributed += basePayout;
        }

        var leftover = checked((long)(totalPool - distributed));

        winnerShares.Sort((left, right) =>
        {
            var remainderCompare = right.Remainder.CompareTo(left.Remainder);
            if (remainderCompare != 0)
            {
                return remainderCompare;
            }

            var createdAtCompare = left.Prediction.CreatedAtUtc.CompareTo(right.Prediction.CreatedAtUtc);
            if (createdAtCompare != 0)
            {
                return createdAtCompare;
            }

            return left.Prediction.Id.Value.CompareTo(right.Prediction.Id.Value);
        });

        for (var i = 0; i < winnerShares.Count; i++)
        {
            var bonus = i < leftover ? 1L : 0L;
            var finalAmount = checked(winnerShares[i].BasePayout + bonus);
            payouts[winnerShares[i].Prediction.Id] = Points.FromTrusted(finalAmount);
        }

        return payouts;
    }
}
