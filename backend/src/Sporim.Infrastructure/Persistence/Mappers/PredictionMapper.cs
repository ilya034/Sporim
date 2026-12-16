using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Predictions;
using Sporim.Domain.Predictions.ValueObjects;
using Sporim.Domain.Primitives.Ids;
using Sporim.Infrastructure.Persistence.Entities;

namespace Sporim.Infrastructure.Persistence.Mappers;

internal static class PredictionMapper
{
    public static PredictionEntity ToEntity(Prediction prediction)
    {
        return new PredictionEntity
        {
            Id = prediction.Id.Value,
            ShortCode = prediction.ShortCode.Value,
            UserId = prediction.UserId.Value,
            EventId = prediction.EventId.Value,
            OutcomeId = prediction.OutcomeId.Value,
            StakeAmount = prediction.StakeAmount.Value,
            Coefficient = prediction.Coefficient,
            EstimatedProbability = prediction.EstimatedProbability?.Value,
            ThesisText = prediction.Thesis?.Value,
            IdempotencyKey = prediction.IdempotencyKey.Value,
            CreatedAtUtc = prediction.CreatedAtUtc,
            CanceledAtUtc = prediction.CanceledAtUtc
        };
    }

    public static void ApplyToEntity(Prediction prediction, PredictionEntity entity)
    {
        entity.CanceledAtUtc = prediction.CanceledAtUtc;
    }

    public static Prediction ToDomain(PredictionEntity entity)
    {
        var shortCode = RehydrationGuard.Unwrap(ShortCode.Create(entity.ShortCode), nameof(entity.ShortCode));
        var estimatedProbability = entity.EstimatedProbability.HasValue
            ? RehydrationGuard.Unwrap(
                EstimatedProbability.Create(entity.EstimatedProbability.Value),
                nameof(entity.EstimatedProbability))
            : (EstimatedProbability?)null;
        var thesis = RehydrationGuard.Unwrap(ThesisText.CreateOptional(entity.ThesisText), nameof(entity.ThesisText));
        var idempotencyKey = RehydrationGuard.Unwrap(
            IdempotencyKey.Create(entity.IdempotencyKey),
            nameof(entity.IdempotencyKey));

        return Prediction.Rehydrate(
            new PredictionId(entity.Id),
            shortCode,
            new UserId(entity.UserId),
            new EventId(entity.EventId),
            new OutcomeId(entity.OutcomeId),
            Points.FromTrusted(entity.StakeAmount),
            estimatedProbability,
            thesis,
            idempotencyKey,
            entity.CreatedAtUtc,
            entity.Coefficient,
            entity.CanceledAtUtc);
    }
}
