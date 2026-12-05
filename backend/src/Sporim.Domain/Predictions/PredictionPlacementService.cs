using Sporim.Domain.Events;
using Sporim.Domain.IdentityWallet;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Predictions.ValueObjects;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Predictions;

public sealed class PredictionPlacementService
{
    public Result<PredictionPlacementOutcome> PlaceOrReplayPrediction(
        PredictionEvent predictionEvent,
        Wallet wallet,
        OutcomeId outcomeId,
        Points stake,
        EstimatedProbability? estimatedProbability,
        ThesisText? thesis,
        IdempotencyKey idempotencyKey,
        ShortCode shortCode,
        DateTimeOffset utcNow,
        Prediction? existingByIdempotencyKey = null,
        Prediction? existingByUserAndEvent = null,
        PredictionId? predictionId = null)
    {
        ArgumentNullException.ThrowIfNull(predictionEvent);
        ArgumentNullException.ThrowIfNull(wallet);
        ArgumentNullException.ThrowIfNull(shortCode);

        if (idempotencyKey.IsEmpty)
        {
            return Result<PredictionPlacementOutcome>.Failure(DomainError.Validation(
                "idempotencyKey",
                "Заголовок Idempotency-Key должен содержать непустой UUID."));
        }

        if (existingByIdempotencyKey is not null)
        {
            if (existingByIdempotencyKey.UserId != wallet.UserId ||
                existingByIdempotencyKey.EventId != predictionEvent.Id)
            {
                return Result<PredictionPlacementOutcome>.Failure(DomainError.Validation(
                    "idempotencyKey",
                    "Ключ идемпотентности уже использован для другого прогноза."));
            }

            return Result<PredictionPlacementOutcome>.Success(new PredictionPlacementOutcome(
                existingByIdempotencyKey,
                wallet.Balance,
                true));
        }

        if (existingByUserAndEvent is not null)
        {
            if (existingByUserAndEvent.UserId != wallet.UserId ||
                existingByUserAndEvent.EventId != predictionEvent.Id)
            {
                return Result<PredictionPlacementOutcome>.Failure(DomainError.Validation(
                    "predictions",
                    "Существующий прогноз не соответствует текущему пользователю или событию."));
            }

            return Result<PredictionPlacementOutcome>.Success(new PredictionPlacementOutcome(
                existingByUserAndEvent,
                wallet.Balance,
                true));
        }

        var placeResult = PlacePrediction(
            predictionEvent,
            wallet,
            outcomeId,
            stake,
            estimatedProbability,
            thesis,
            idempotencyKey,
            shortCode,
            utcNow,
            predictionId);

        return placeResult.IsFailure
            ? Result<PredictionPlacementOutcome>.Failure(placeResult.Error!)
            : Result<PredictionPlacementOutcome>.Success(new PredictionPlacementOutcome(
                placeResult.Value,
                wallet.Balance,
                false));
    }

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

        if (predictionId.HasValue && predictionId.Value.IsEmpty)
        {
            return Result<Prediction>.Failure(DomainError.Validation(
                "predictionId",
                "Идентификатор прогноза не может быть пустым."));
        }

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

        var id = predictionId ?? PredictionId.New();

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
