using Sporim.Domain.Events;
using Sporim.Domain.Events.Enums;
using Sporim.Domain.IdentityWallet;
using Sporim.Domain.IdentityWallet.Enums;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Predictions;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Resolution.Services;

public sealed class EventRefundService
{
    public Result<IReadOnlyList<UserId>> RefundCanceledEvent(
        PredictionEvent predictionEvent,
        IReadOnlyCollection<Prediction> eventPredictions,
        IReadOnlyDictionary<UserId, Wallet> walletsByUserId,
        DateTimeOffset utcNow)
    {
        ArgumentNullException.ThrowIfNull(predictionEvent);
        ArgumentNullException.ThrowIfNull(eventPredictions);
        ArgumentNullException.ThrowIfNull(walletsByUserId);

        if (predictionEvent.Status != EventStatus.Canceled)
        {
            return Result<IReadOnlyList<UserId>>.Failure(DomainError.InvalidDraftState(
                "Возврат ставок возможен только для отменённого события."));
        }

        var seenPredictionIds = new HashSet<PredictionId>(eventPredictions.Count);
        var activePredictions = new List<Prediction>(eventPredictions.Count);

        foreach (var prediction in eventPredictions)
        {
            if (prediction is null)
            {
                return Result<IReadOnlyList<UserId>>.Failure(DomainError.Validation(
                    "predictions",
                    "Список прогнозов не может содержать пустые элементы."));
            }

            if (prediction.EventId != predictionEvent.Id)
            {
                return Result<IReadOnlyList<UserId>>.Failure(DomainError.Validation(
                    "predictions",
                    $"Прогноз {prediction.Id} не принадлежит событию {predictionEvent.Id}."));
            }

            if (!seenPredictionIds.Add(prediction.Id))
            {
                return Result<IReadOnlyList<UserId>>.Failure(DomainError.Validation(
                    "predictions",
                    $"Прогноз {prediction.Id} дублируется в списке возврата ставок."));
            }

            if (prediction.IsCanceled)
            {
                continue;
            }

            activePredictions.Add(prediction);

            if (!prediction.StakeAmount.IsZero)
            {
                if (!walletsByUserId.TryGetValue(prediction.UserId, out var wallet) || wallet is null)
                {
                    return Result<IReadOnlyList<UserId>>.Failure(DomainError.Validation(
                        "wallets",
                        $"Не найден кошелёк пользователя {prediction.UserId} для возврата ставки."));
                }

                if (wallet.UserId != prediction.UserId)
                {
                    return Result<IReadOnlyList<UserId>>.Failure(DomainError.Validation(
                        "wallets",
                        $"Кошелёк в словаре не соответствует пользователю {prediction.UserId}."));
                }
            }
        }

        var newlyRefundedUsers = new List<UserId>();
        var newlyRefundedUserSet = new HashSet<UserId>();

        foreach (var prediction in activePredictions)
        {
            if (prediction.StakeAmount.IsZero)
            {
                continue;
            }

            var wallet = walletsByUserId[prediction.UserId];
            var predictionReference = LedgerReference.ForPrediction(prediction.Id);
            var wasAlreadyRefunded = wallet.HasAppliedOperation(LedgerReason.Refund, predictionReference);

            var refundResult = wallet.CreditRefund(
                prediction.StakeAmount,
                prediction.Id,
                predictionEvent.Title.Value,
                utcNow);

            if (refundResult.IsFailure)
            {
                return Result<IReadOnlyList<UserId>>.Failure(refundResult.Error!);
            }

            if (!wasAlreadyRefunded && newlyRefundedUserSet.Add(prediction.UserId))
            {
                newlyRefundedUsers.Add(prediction.UserId);
            }
        }

        return Result<IReadOnlyList<UserId>>.Success(newlyRefundedUsers.AsReadOnly());
    }
}
