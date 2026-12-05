using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Primitives.Ids;

public readonly record struct ResolutionId(Guid Value)
{
    public bool IsEmpty => Value == Guid.Empty;

    public static ResolutionId New()
    {
        return new ResolutionId(Guid.NewGuid());
    }

    public static Result<ResolutionId> Create(Guid value, string fieldName = "resolutionId")
    {
        return value == Guid.Empty
            ? Result<ResolutionId>.Failure(DomainError.Validation(fieldName,
                "Идентификатор резолюции не может быть пустым."))
            : Result<ResolutionId>.Success(new ResolutionId(value));
    }

    public override string ToString()
    {
        return Value.ToString();
    }
}
