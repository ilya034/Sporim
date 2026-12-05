using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Predictions;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;
using Sporim.Domain.Resolution.Policies;

namespace Sporim.Domain.Resolution.Services;

public sealed class EventSettlementService
{
    public Result<IReadOnlyList<PredictionSettlement>> SettleEvent(
        EventResolution resolution,
        IReadOnlyCollection<Prediction> eventPredictions,
        IPayoutPolicy payoutPolicy,
        DateTimeOffset utcNow,
        IReadOnlySet<PredictionId>? alreadySettledPredictionIds = null)
    {
        ArgumentNullException.ThrowIfNull(resolution);
        ArgumentNullException.ThrowIfNull(eventPredictions);
        ArgumentNullException.ThrowIfNull(payoutPolicy);

        var seenPredictionIds = new HashSet<PredictionId>(eventPredictions.Count);
        foreach (var prediction in eventPredictions)
        {
            if (prediction is null)
            {
                return Result<IReadOnlyList<PredictionSettlement>>.Failure(DomainError.Validation(
                    "predictions",
                    "Список прогнозов не может содержать пустые элементы."));
            }

            if (prediction.EventId != resolution.EventId)
            {
                return Result<IReadOnlyList<PredictionSettlement>>.Failure(DomainError.Validation(
                    "predictions",
                    $"Прогноз {prediction.Id} не принадлежит событию {resolution.EventId}."));
            }

            if (!seenPredictionIds.Add(prediction.Id))
            {
                return Result<IReadOnlyList<PredictionSettlement>>.Failure(DomainError.Validation(
                    "predictions",
                    $"Прогноз {prediction.Id} дублируется в списке расчёта события."));
            }
        }

        var payouts = payoutPolicy.CalculatePayouts(eventPredictions, resolution.WinningOutcomeId);
        var settlements = new List<PredictionSettlement>(eventPredictions.Count);

        foreach (var prediction in eventPredictions)
        {
            if (alreadySettledPredictionIds is not null && alreadySettledPredictionIds.Contains(prediction.Id))
            {
                continue;
            }

            var isWin = prediction.OutcomeId == resolution.WinningOutcomeId;
            var payout = payouts.GetValueOrDefault(prediction.Id, Points.Zero);

            var settlementResult = PredictionSettlement.Create(
                prediction.Id,
                resolution.EventId,
                prediction.UserId,
                isWin,
                payout,
                utcNow);

            if (settlementResult.IsFailure)
            {
                return Result<IReadOnlyList<PredictionSettlement>>.Failure(settlementResult.Error!);
            }

            settlements.Add(settlementResult.Value);
        }

        return Result<IReadOnlyList<PredictionSettlement>>.Success(settlements.AsReadOnly());
    }
}
