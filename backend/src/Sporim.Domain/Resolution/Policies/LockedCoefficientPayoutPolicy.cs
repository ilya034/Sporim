using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Predictions;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Domain.Resolution.Policies;

/// <summary>
///     Политика расчёта выплат по коэффициенту, зафиксированному в каждой ставке на момент принятия.
/// </summary>
public sealed class LockedCoefficientPayoutPolicy : IPayoutPolicy
{
    public IReadOnlyDictionary<PredictionId, Points> CalculatePayouts(
        IReadOnlyCollection<Prediction> predictions,
        OutcomeId winningOutcomeId)
    {
        ArgumentNullException.ThrowIfNull(predictions);

        if (winningOutcomeId.IsEmpty)
        {
            throw new ArgumentException("Идентификатор победного исхода не может быть пустым.",
                nameof(winningOutcomeId));
        }

        var payouts = new Dictionary<PredictionId, Points>(predictions.Count);
        EventId? commonEventId = null;
        var seenPredictionIds = new HashSet<PredictionId>(predictions.Count);

        foreach (var prediction in predictions)
        {
            if (prediction is null)
            {
                throw new ArgumentException("Список прогнозов не может содержать пустые элементы.",
                    nameof(predictions));
            }

            if (commonEventId is null)
            {
                commonEventId = prediction.EventId;
            }
            else if (prediction.EventId != commonEventId.Value)
            {
                throw new ArgumentException("Все прогнозы в расчёте выплат должны принадлежать одному событию.",
                    nameof(predictions));
            }

            if (!seenPredictionIds.Add(prediction.Id))
            {
                throw new ArgumentException($"Прогноз {prediction.Id} дублируется в расчёте выплат.",
                    nameof(predictions));
            }

            if (prediction.IsCanceled || prediction.OutcomeId != winningOutcomeId || prediction.StakeAmount.IsZero)
            {
                payouts[prediction.Id] = Points.Zero;
                continue;
            }

            var rawPayout = Math.Round(
                prediction.StakeAmount.Value * prediction.Coefficient,
                MidpointRounding.AwayFromZero);

            payouts[prediction.Id] = Points.FromTrusted(checked((long)rawPayout));
        }

        return payouts;
    }
}
