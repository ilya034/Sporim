using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Primitives.Ids;

public readonly record struct EventId(Guid Value)
{
    public bool IsEmpty => Value == Guid.Empty;

    public static EventId New()
    {
        return new EventId(Guid.NewGuid());
    }

    public static Result<EventId> Create(Guid value, string fieldName = "eventId")
    {
        return value == Guid.Empty
            ? Result<EventId>.Failure(DomainError.Validation(fieldName, "Идентификатор события не может быть пустым."))
            : Result<EventId>.Success(new EventId(value));
    }

    public override string ToString()
    {
        return Value.ToString();
    }
}
