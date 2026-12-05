using Sporim.Domain.Events;
using Sporim.Domain.IdentityWallet;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Predictions.ValueObjects;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Predictions;

public sealed class PredictionPlacementService
{
    public Result<Prediction> PlacePrediction(
        PredictionEvent predictionEvent,
        Wallet wallet,
        OutcomeId outcomeId,
        Points stake,
        EstimatedProbability? estimatedProbability,
        ThesisText? thesis,
        IdempotencyKey idempotencyKey,
        ShortCode shortCode,
        DateTimeOffset utcNow,
        PredictionId? predictionId = null)
    {
        ArgumentNullException.ThrowIfNull(predictionEvent);
        ArgumentNullException.ThrowIfNull(wallet);
        ArgumentNullException.ThrowIfNull(shortCode);

        if (!predictionEvent.CanAcceptPredictions(utcNow))
        {
            return Result<Prediction>.Failure(DomainError.EventClosed());
        }

        if (!predictionEvent.HasOutcome(outcomeId))
        {
            return Result<Prediction>.Failure(DomainError.Validation(
                "outcomeId",
                "Выбранный исход не принадлежит данному событию."));
        }

        var id = predictionId is { IsEmpty: false } ? predictionId.Value : PredictionId.New();

        var predictionResult = Prediction.Create(
            id,
            shortCode,
            wallet.UserId,
            predictionEvent.Id,
            outcomeId,
            stake,
            estimatedProbability,
            thesis,
            idempotencyKey,
            utcNow);

        if (predictionResult.IsFailure)
        {
            return predictionResult;
        }

        var debitResult = wallet.DebitForPrediction(stake, id, predictionEvent.Title.Value, utcNow);
        if (debitResult.IsFailure)
        {
            return Result<Prediction>.Failure(debitResult.Error!);
        }

        return predictionResult;
    }
}
