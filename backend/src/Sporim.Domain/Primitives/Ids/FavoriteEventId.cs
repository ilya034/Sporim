using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Primitives.Ids;

public readonly record struct FavoriteEventId(Guid Value)
{
    public bool IsEmpty => Value == Guid.Empty;

    public static FavoriteEventId New()
    {
        return new FavoriteEventId(Guid.NewGuid());
    }

    public static Result<FavoriteEventId> Create(Guid value, string fieldName = "favoriteEventId")
    {
        return value == Guid.Empty
            ? Result<FavoriteEventId>.Failure(DomainError.Validation(fieldName,
                "Идентификатор избранного события не может быть пустым."))
            : Result<FavoriteEventId>.Success(new FavoriteEventId(value));
    }

    public override string ToString()
    {
        return Value.ToString();
    }
}
