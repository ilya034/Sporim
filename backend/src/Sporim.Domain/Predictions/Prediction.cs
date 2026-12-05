using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Predictions.DomainEvents;
using Sporim.Domain.Predictions.ValueObjects;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Predictions;

/// <summary>
///     Строго неизменяемый агрегат прогноза (соответствует REVOKE UPDATE, DELETE ON predictions в PostgreSQL).
/// </summary>
public sealed class Prediction : AggregateRoot<PredictionId>
{
    private Prediction(
        PredictionId id,
        ShortCode shortCode,
        UserId userId,
        EventId eventId,
        OutcomeId outcomeId,
        Points stakeAmount,
        EstimatedProbability? estimatedProbability,
        ThesisText? thesis,
        IdempotencyKey idempotencyKey,
        DateTimeOffset createdAtUtc)
        : base(id)
    {
        ShortCode = shortCode;
        UserId = userId;
        EventId = eventId;
        OutcomeId = outcomeId;
        StakeAmount = stakeAmount;
        EstimatedProbability = estimatedProbability;
        Thesis = thesis;
        IdempotencyKey = idempotencyKey;
        CreatedAtUtc = createdAtUtc.ToUniversalTime();
    }

    public ShortCode ShortCode { get; }
    public UserId UserId { get; }
    public EventId EventId { get; }
    public OutcomeId OutcomeId { get; }
    public Points StakeAmount { get; }
    public EstimatedProbability? EstimatedProbability { get; }
    public ThesisText? Thesis { get; }
    public IdempotencyKey IdempotencyKey { get; }
    public DateTimeOffset CreatedAtUtc { get; }

    public static Result<Prediction> Create(
        PredictionId id,
        ShortCode shortCode,
        UserId userId,
        EventId eventId,
        OutcomeId outcomeId,
        Points stakeAmount,
        EstimatedProbability? estimatedProbability,
        ThesisText? thesis,
        IdempotencyKey idempotencyKey,
        DateTimeOffset utcNow)
    {
        ArgumentNullException.ThrowIfNull(shortCode);

        if (id.IsEmpty)
        {
            return Result<Prediction>.Failure(DomainError.Validation("predictionId",
                "Идентификатор прогноза не может быть пустым."));
        }

        if (userId.IsEmpty)
        {
            return Result<Prediction>.Failure(DomainError.Validation("userId",
                "Идентификатор пользователя не может быть пустым."));
        }

        if (eventId.IsEmpty)
        {
            return Result<Prediction>.Failure(DomainError.Validation("eventId",
                "Идентификатор события не может быть пустым."));
        }

        if (outcomeId.IsEmpty)
        {
            return Result<Prediction>.Failure(DomainError.Validation("outcomeId",
                "Идентификатор исхода не может быть пустым."));
        }

        if (idempotencyKey.IsEmpty)
        {
            return Result<Prediction>.Failure(DomainError.Validation("idempotencyKey",
                "Заголовок Idempotency-Key должен содержать непустой UUID."));
        }

        if (estimatedProbability.HasValue && !estimatedProbability.Value.IsValid)
        {
            return Result<Prediction>.Failure(DomainError.Validation(
                "estimatedProbability",
                $"Оценка вероятности должна быть в диапазоне от {ValueObjects.EstimatedProbability.MinValue} до {ValueObjects.EstimatedProbability.MaxValue}."));
        }

        var prediction = new Prediction(
            id,
            shortCode,
            userId,
            eventId,
            outcomeId,
            stakeAmount,
            estimatedProbability,
            thesis,
            idempotencyKey,
            utcNow);

        prediction.RaiseDomainEvent(new PredictionCreatedDomainEvent(
            id,
            shortCode,
            userId,
            eventId,
            outcomeId,
            stakeAmount,
            prediction.CreatedAtUtc));

        return Result<Prediction>.Success(prediction);
    }
}
