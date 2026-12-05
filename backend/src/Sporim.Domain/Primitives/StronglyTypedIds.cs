namespace Sporim.Domain.Primitives;

public readonly record struct UserId(Guid Value)
{
    public static UserId New() => new(Guid.NewGuid());

    public static Result<UserId> Create(Guid value, string fieldName = "userId") =>
        value == Guid.Empty
            ? Result<UserId>.Failure(DomainError.Validation(fieldName, "Идентификатор пользователя не может быть пустым."))
            : Result<UserId>.Success(new UserId(value));

    public bool IsEmpty => Value == Guid.Empty;

    public override string ToString() => Value.ToString();
}

public readonly record struct EventId(Guid Value)
{
    public static EventId New() => new(Guid.NewGuid());

    public static Result<EventId> Create(Guid value, string fieldName = "eventId") =>
        value == Guid.Empty
            ? Result<EventId>.Failure(DomainError.Validation(fieldName, "Идентификатор события не может быть пустым."))
            : Result<EventId>.Success(new EventId(value));

    public bool IsEmpty => Value == Guid.Empty;

    public override string ToString() => Value.ToString();
}

public readonly record struct OutcomeId(Guid Value)
{
    public static OutcomeId New() => new(Guid.NewGuid());

    public static Result<OutcomeId> Create(Guid value, string fieldName = "outcomeId") =>
        value == Guid.Empty
            ? Result<OutcomeId>.Failure(DomainError.Validation(fieldName, "Идентификатор исхода не может быть пустым."))
            : Result<OutcomeId>.Success(new OutcomeId(value));

    public bool IsEmpty => Value == Guid.Empty;

    public override string ToString() => Value.ToString();
}

public readonly record struct PredictionId(Guid Value)
{
    public static PredictionId New() => new(Guid.NewGuid());

    public static Result<PredictionId> Create(Guid value, string fieldName = "predictionId") =>
        value == Guid.Empty
            ? Result<PredictionId>.Failure(DomainError.Validation(fieldName, "Идентификатор прогноза не может быть пустым."))
            : Result<PredictionId>.Success(new PredictionId(value));

    public bool IsEmpty => Value == Guid.Empty;

    public override string ToString() => Value.ToString();
}

public readonly record struct LedgerEntryId(Guid Value)
{
    public static LedgerEntryId New() => new(Guid.NewGuid());

    public bool IsEmpty => Value == Guid.Empty;

    public override string ToString() => Value.ToString();
}

public readonly record struct ResolutionId(Guid Value)
{
    public static ResolutionId New() => new(Guid.NewGuid());

    public bool IsEmpty => Value == Guid.Empty;

    public override string ToString() => Value.ToString();
}

public readonly record struct AuditLogId(Guid Value)
{
    public static AuditLogId New() => new(Guid.NewGuid());

    public bool IsEmpty => Value == Guid.Empty;

    public override string ToString() => Value.ToString();
}

public readonly record struct FavoriteEventId(Guid Value)
{
    public static FavoriteEventId New() => new(Guid.NewGuid());

    public bool IsEmpty => Value == Guid.Empty;

    public override string ToString() => Value.ToString();
}
