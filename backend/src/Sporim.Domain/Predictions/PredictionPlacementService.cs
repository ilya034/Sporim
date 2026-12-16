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
        PredictionId? predictionId = null,
        decimal coefficient = PredictionPricing.DefaultCoefficient,
        decimal? expectedCoefficient = null)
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
            predictionId,
            coefficient,
            expectedCoefficient);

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
        PredictionId? predictionId = null,
        decimal coefficient = PredictionPricing.DefaultCoefficient,
        decimal? expectedCoefficient = null)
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

        if (coefficient <= 0m)
        {
            return Result<Prediction>.Failure(DomainError.Validation(
                "coefficient",
                "Коэффициент ставки должен быть положительным."));
        }

        var normalizedCoefficient = Math.Round(coefficient, 2, MidpointRounding.AwayFromZero);
        if (expectedCoefficient.HasValue && expectedCoefficient.Value != normalizedCoefficient)
        {
            return Result<Prediction>.Failure(DomainError.CoefficientChanged());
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
            utcNow,
            normalizedCoefficient);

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
