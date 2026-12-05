using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Predictions.ValueObjects;

public readonly record struct EstimatedProbability
{
    public const short MinValue = 1;
    public const short MaxValue = 99;

    private EstimatedProbability(short value)
    {
        Value = value;
    }

    public short Value { get; }

    public bool IsValid => Value is >= MinValue and <= MaxValue;

    public decimal AsDecimal()
    {
        return Value / 100m;
    }

    public static Result<EstimatedProbability> Create(int value)
    {
        return value is < MinValue or > MaxValue
            ? Result<EstimatedProbability>.Failure(DomainError.Validation(
                "estimatedProbability",
                $"Оценка вероятности должна быть в диапазоне от {MinValue} до {MaxValue}."))
            : Result<EstimatedProbability>.Success(new EstimatedProbability((short)value));
    }

    public override string ToString()
    {
        return $"{Value}%";
    }
}
