using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.IdentityWallet.ValueObjects;

public readonly record struct PointsDelta
{
    private PointsDelta(long value)
    {
        Value = value;
    }

    public long Value { get; }

    public bool IsValid => Value != 0;
    public bool IsCredit => Value > 0;
    public bool IsDebit => Value < 0;

    public static Result<PointsDelta> Create(long value)
    {
        return value == 0
            ? Result<PointsDelta>.Failure(DomainError.Validation("amountDelta",
                "Сумма проводки не может быть равна нулю."))
            : Result<PointsDelta>.Success(new PointsDelta(value));
    }

    public static PointsDelta Credit(Points amount)
    {
        if (amount.IsZero)
        {
            throw new ArgumentOutOfRangeException(nameof(amount),
                "Сумма кредитовой проводки должна быть положительной.");
        }

        return new PointsDelta(amount.Value);
    }

    public static PointsDelta Debit(Points amount)
    {
        if (amount.IsZero)
        {
            throw new ArgumentOutOfRangeException(nameof(amount),
                "Сумма дебетовой проводки должна быть положительной.");
        }

        return new PointsDelta(checked(-amount.Value));
    }

    public override string ToString()
    {
        return Value.ToString();
    }
}
