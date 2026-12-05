using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Primitives.Ids;

public readonly record struct UserId(Guid Value)
{
    public bool IsEmpty => Value == Guid.Empty;

    public static UserId New()
    {
        return new UserId(Guid.NewGuid());
    }

    public static Result<UserId> Create(Guid value, string fieldName = "userId")
    {
        return value == Guid.Empty
            ? Result<UserId>.Failure(DomainError.Validation(fieldName,
                "Идентификатор пользователя не может быть пустым."))
            : Result<UserId>.Success(new UserId(value));
    }

    public override string ToString()
    {
        return Value.ToString();
    }
}
