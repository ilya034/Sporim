using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.IdentityWallet.ValueObjects;

public readonly record struct Points : IComparable<Points>
{
    private Points(long value)
    {
        Value = value;
    }

    public long Value { get; }

    public static Points Zero => new(0);

    public bool IsZero => Value == 0;

    public int CompareTo(Points other)
    {
        return Value.CompareTo(other.Value);
    }

    public static Result<Points> Create(long value, string fieldName = "stake")
    {
        return value < 0
            ? Result<Points>.Failure(
                DomainError.Validation(fieldName, "Количество баллов не может быть отрицательным."))
            : Result<Points>.Success(new Points(value));
    }

    public static Points FromTrusted(long value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        return new Points(value);
    }

    public Points Add(Points other)
    {
        return new Points(checked(Value + other.Value));
    }

    public Result<Points> Subtract(Points other)
    {
        return other.Value > Value
            ? Result<Points>.Failure(DomainError.InsufficientBalance())
            : Result<Points>.Success(new Points(Value - other.Value));
    }

    public static bool operator <(Points left, Points right)
    {
        return left.Value < right.Value;
    }

    public static bool operator >(Points left, Points right)
    {
        return left.Value > right.Value;
    }

    public static bool operator <=(Points left, Points right)
    {
        return left.Value <= right.Value;
    }

    public static bool operator >=(Points left, Points right)
    {
        return left.Value >= right.Value;
    }

    public override string ToString()
    {
        return Value.ToString();
    }
}
