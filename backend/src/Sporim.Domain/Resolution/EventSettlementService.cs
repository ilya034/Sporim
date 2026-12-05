using Sporim.Domain.IdentityWallet;
using Sporim.Domain.Predictions;
using Sporim.Domain.Primitives;

namespace Sporim.Domain.Resolution;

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

        foreach (var prediction in eventPredictions)
        {
            if (prediction.EventId != resolution.EventId)
            {
                return Result<IReadOnlyList<PredictionSettlement>>.Failure(DomainError.Validation(
                    "predictions",
                    $"Прогноз {prediction.Id} не принадлежит событию {resolution.EventId}."));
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
