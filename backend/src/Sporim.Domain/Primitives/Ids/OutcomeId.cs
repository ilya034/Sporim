using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Primitives.Ids;

public readonly record struct OutcomeId(Guid Value)
{
    public bool IsEmpty => Value == Guid.Empty;

    public static OutcomeId New()
    {
        return new OutcomeId(Guid.NewGuid());
    }

    public static Result<OutcomeId> Create(Guid value, string fieldName = "outcomeId")
    {
        return value == Guid.Empty
            ? Result<OutcomeId>.Failure(DomainError.Validation(fieldName, "Идентификатор исхода не может быть пустым."))
            : Result<OutcomeId>.Success(new OutcomeId(value));
    }

    public override string ToString()
    {
        return Value.ToString();
    }
}
