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

        if (winningOutcomeId.IsEmpty)
        {
            throw new ArgumentException("Идентификатор победного исхода не может быть пустым.",
                nameof(winningOutcomeId));
        }

        var payouts = new Dictionary<PredictionId, Points>(predictions.Count);
        EventId? commonEventId = null;
        var seenPredictionIds = new HashSet<PredictionId>(predictions.Count);
        var seenUserIds = new HashSet<UserId>(predictions.Count);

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

            if (!seenUserIds.Add(prediction.UserId))
            {
                throw new ArgumentException(
                    $"Пользователь {prediction.UserId} имеет более одного прогноза в расчёте выплат.",
                    nameof(predictions));
            }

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
