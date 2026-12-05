using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Predictions.ValueObjects;

public readonly record struct IdempotencyKey
{
    private IdempotencyKey(Guid value)
    {
        Value = value;
    }

    public Guid Value { get; }

    public bool IsEmpty => Value == Guid.Empty;

    public static Result<IdempotencyKey> Create(Guid value)
    {
        return value == Guid.Empty
            ? Result<IdempotencyKey>.Failure(DomainError.Validation("idempotencyKey",
                "Заголовок Idempotency-Key должен содержать непустой UUID."))
            : Result<IdempotencyKey>.Success(new IdempotencyKey(value));
    }

    public static IdempotencyKey New()
    {
        return new IdempotencyKey(Guid.NewGuid());
    }

    public override string ToString()
    {
        return Value.ToString();
    }
}
