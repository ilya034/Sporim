using Sporim.Domain.IdentityWallet.Enums;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.IdentityWallet.ValueObjects;

public sealed record LedgerReference
{
    private LedgerReference(LedgerReferenceType type, Guid referenceId)
    {
        Type = type;
        ReferenceId = referenceId;
    }

    public LedgerReferenceType Type { get; }
    public Guid ReferenceId { get; }

    public static Result<LedgerReference> Create(LedgerReferenceType type, Guid referenceId)
    {
        if (!Enum.IsDefined(type))
        {
            return Result<LedgerReference>.Failure(DomainError.Validation("referenceType",
                "Указан неизвестный тип связанной сущности проводки."));
        }

        if (referenceId == Guid.Empty)
        {
            return Result<LedgerReference>.Failure(DomainError.Validation("referenceId",
                "Идентификатор связанной сущности проводки не может быть пустым."));
        }

        return Result<LedgerReference>.Success(new LedgerReference(type, referenceId));
    }

    public static LedgerReference ForSystem(UserId userId)
    {
        if (userId.IsEmpty)
        {
            throw new ArgumentException("Идентификатор пользователя не может быть пустым.", nameof(userId));
        }

        return new LedgerReference(LedgerReferenceType.System, userId.Value);
    }

    public static LedgerReference ForPrediction(PredictionId predictionId)
    {
        if (predictionId.IsEmpty)
        {
            throw new ArgumentException("Идентификатор прогноза не может быть пустым.", nameof(predictionId));
        }

        return new LedgerReference(LedgerReferenceType.Prediction, predictionId.Value);
    }

    public static LedgerReference ForEvent(EventId eventId)
    {
        if (eventId.IsEmpty)
        {
            throw new ArgumentException("Идентификатор события не может быть пустым.", nameof(eventId));
        }

        return new LedgerReference(LedgerReferenceType.Event, eventId.Value);
    }
}
