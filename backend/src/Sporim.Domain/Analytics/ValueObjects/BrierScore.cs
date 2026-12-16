using Sporim.Domain.Predictions.ValueObjects;

namespace Sporim.Domain.Analytics.ValueObjects;

public readonly record struct BrierScore
{
    private readonly bool _isInitialized;

    private BrierScore(decimal value)
    {
        Value = value;
        _isInitialized = true;
    }

    public decimal Value { get; }

    public bool IsValid => _isInitialized && Value is >= 0m and <= 1m;

    public static BrierScore Rehydrate(decimal value)
    {
        if (value is < 0m or > 1m)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Brier Score должен быть в диапазоне от 0 до 1.");
        }

        return new BrierScore(Math.Round(value, 4, MidpointRounding.AwayFromZero));
    }

    public static BrierScore? Calculate(IEnumerable<(EstimatedProbability Probability, bool IsWin)> samples)
    {
        ArgumentNullException.ThrowIfNull(samples);

        var count = 0;
        var squaredErrorSum = 0m;

        foreach (var (probability, isWin) in samples)
        {
            if (!probability.IsValid)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(samples),
                    $"Оценка вероятности должна быть в диапазоне от {EstimatedProbability.MinValue} до {EstimatedProbability.MaxValue}.");
            }

            var p = probability.AsDecimal();
            var actual = isWin ? 1m : 0m;
            var diff = p - actual;
            squaredErrorSum += diff * diff;
            count++;
        }

        if (count == 0)
        {
            return null;
        }

        var mean = Math.Round(squaredErrorSum / count, 4, MidpointRounding.AwayFromZero);
        return new BrierScore(mean);
    }

    public override string ToString()
    {
        return Value.ToString("0.0000");
    }
}
