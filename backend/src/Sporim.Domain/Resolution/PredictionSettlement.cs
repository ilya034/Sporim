using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Resolution;

/// <summary>
///     Append-only запись результата расчёта конкретного прогноза (вынесена из predictions для 100% неизменяемости).
/// </summary>
public sealed class PredictionSettlement : Entity<PredictionId>
{
    private PredictionSettlement(
        PredictionId predictionId,
        EventId eventId,
        UserId userId,
        bool isWin,
        Points payoutAmount,
        DateTimeOffset settledAtUtc)
        : base(predictionId)
    {
        EventId = eventId;
        UserId = userId;
        IsWin = isWin;
        PayoutAmount = payoutAmount;
        SettledAtUtc = settledAtUtc.ToUniversalTime();
    }

    public PredictionId PredictionId => Id;
    public EventId EventId { get; }
    public UserId UserId { get; }
    public bool IsWin { get; }
    public Points PayoutAmount { get; }
    public DateTimeOffset SettledAtUtc { get; }

    public static Result<PredictionSettlement> Create(
        PredictionId predictionId,
        EventId eventId,
        UserId userId,
        bool isWin,
        Points payoutAmount,
        DateTimeOffset utcNow)
    {
        if (predictionId.IsEmpty)
        {
            return Result<PredictionSettlement>.Failure(DomainError.Validation("predictionId",
                "Идентификатор прогноза не может быть пустым."));
        }

        if (eventId.IsEmpty)
        {
            return Result<PredictionSettlement>.Failure(DomainError.Validation("eventId",
                "Идентификатор события не может быть пустым."));
        }

        if (userId.IsEmpty)
        {
            return Result<PredictionSettlement>.Failure(DomainError.Validation("userId",
                "Идентификатор пользователя не может быть пустым."));
        }

        if (!isWin && !payoutAmount.IsZero)
        {
            return Result<PredictionSettlement>.Failure(DomainError.Validation("payoutAmount",
                "Проигравший прогноз не может иметь ненулевую выплату."));
        }

        return Result<PredictionSettlement>.Success(new PredictionSettlement(
            predictionId,
            eventId,
            userId,
            isWin,
            payoutAmount,
            utcNow));
    }
}
