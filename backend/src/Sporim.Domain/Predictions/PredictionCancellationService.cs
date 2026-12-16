using Sporim.Domain.Events;
using Sporim.Domain.IdentityWallet;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Predictions;

public sealed class PredictionCancellationService
{
    public Result<PredictionCancellationOutcome> CancelPrediction(
        Prediction prediction,
        PredictionEvent predictionEvent,
        Wallet wallet,
        bool isSettled,
        DateTimeOffset utcNow)
    {
        ArgumentNullException.ThrowIfNull(prediction);
        ArgumentNullException.ThrowIfNull(predictionEvent);
        ArgumentNullException.ThrowIfNull(wallet);

        if (prediction.UserId != wallet.UserId)
        {
            return Result<PredictionCancellationOutcome>.Failure(DomainError.PredictionNotFound());
        }

        if (prediction.EventId != predictionEvent.Id)
        {
            return Result<PredictionCancellationOutcome>.Failure(DomainError.Validation(
                "eventId",
                "Прогноз не принадлежит указанному событию."));
        }

        var quote = PredictionPricing.QuoteCancellation(prediction.StakeAmount, prediction.Coefficient);

        if (prediction.IsCanceled)
        {
            return Result<PredictionCancellationOutcome>.Success(new PredictionCancellationOutcome(
                prediction,
                wallet.Balance,
                quote,
                WasAlreadyCanceled: true));
        }

        if (!predictionEvent.CanAcceptPredictions(utcNow) || isSettled || prediction.StakeAmount.IsZero)
        {
            return Result<PredictionCancellationOutcome>.Failure(DomainError.PredictionNotCancelable());
        }

        var cancelResult = prediction.Cancel(utcNow);
        if (cancelResult.IsFailure)
        {
            return Result<PredictionCancellationOutcome>.Failure(cancelResult.Error!);
        }

        var refundResult = wallet.CreditPredictionCancellationRefund(
            quote.RefundAmount,
            prediction.Id,
            predictionEvent.Title.Value,
            utcNow);

        if (refundResult.IsFailure)
        {
            return Result<PredictionCancellationOutcome>.Failure(refundResult.Error!);
        }

        return Result<PredictionCancellationOutcome>.Success(new PredictionCancellationOutcome(
            prediction,
            wallet.Balance,
            quote,
            WasAlreadyCanceled: false));
    }
}
