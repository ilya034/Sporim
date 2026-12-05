using Sporim.Domain.IdentityWallet;
using Sporim.Domain.Primitives;

namespace Sporim.Domain.Predictions;

/// <summary>
/// Строго неизменяемый агрегат прогноза (соответствует REVOKE UPDATE, DELETE ON predictions в PostgreSQL).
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
        if (id.IsEmpty)
        {
            return Result<Prediction>.Failure(DomainError.Validation("predictionId", "Идентификатор прогноза не может быть пустым."));
        }

        if (userId.IsEmpty)
        {
            return Result<Prediction>.Failure(DomainError.Validation("userId", "Идентификатор пользователя не может быть пустым."));
        }

        if (eventId.IsEmpty)
        {
            return Result<Prediction>.Failure(DomainError.Validation("eventId", "Идентификатор события не может быть пустым."));
        }

        if (outcomeId.IsEmpty)
        {
            return Result<Prediction>.Failure(DomainError.Validation("outcomeId", "Идентификатор исхода не может быть пустым."));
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
