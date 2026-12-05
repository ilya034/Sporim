using Sporim.Domain.IdentityWallet;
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
        var seenUserIds = new HashSet<UserId>(eventPredictions.Count);
        var hasWinningStakes = false;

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

            if (!seenUserIds.Add(prediction.UserId))
            {
                return Result<IReadOnlyList<PredictionSettlement>>.Failure(DomainError.Validation(
                    "predictions",
                    $"Пользователь {prediction.UserId} имеет более одного прогноза на событие {resolution.EventId}."));
            }

            if (prediction.OutcomeId == resolution.WinningOutcomeId && !prediction.StakeAmount.IsZero)
            {
                hasWinningStakes = true;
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
            var isPoolReturn = !hasWinningStakes && !isWin && !payout.IsZero && payout == prediction.StakeAmount;

            var settlementResult = PredictionSettlement.Create(
                prediction.Id,
                resolution.EventId,
                prediction.UserId,
                isWin,
                payout,
                utcNow,
                isPoolReturn);

            if (settlementResult.IsFailure)
            {
                return Result<IReadOnlyList<PredictionSettlement>>.Failure(settlementResult.Error!);
            }

            settlements.Add(settlementResult.Value);
        }

        return Result<IReadOnlyList<PredictionSettlement>>.Success(settlements.AsReadOnly());
    }

    public Result ApplySettlementToWallet(
        PredictionSettlement settlement,
        Wallet wallet,
        string eventTitle,
        DateTimeOffset utcNow)
    {
        ArgumentNullException.ThrowIfNull(settlement);
        ArgumentNullException.ThrowIfNull(wallet);

        if (wallet.UserId != settlement.UserId)
        {
            return Result.Failure(DomainError.Validation(
                "userId",
                "Кошелёк не принадлежит автору рассчитываемого прогноза."));
        }

        return settlement.IsPoolReturn
            ? wallet.CreditRefund(settlement.PayoutAmount, settlement.EventId, eventTitle, utcNow)
            : wallet.CreditPayout(settlement.PayoutAmount, settlement.EventId, eventTitle, utcNow);
    }
}
