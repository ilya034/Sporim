using Sporim.Domain.Predictions;
using Sporim.Domain.Primitives;

namespace Sporim.Domain.Analytics;

public readonly record struct WinRate
{
    private WinRate(decimal value) => Value = value;

    public decimal Value { get; }

    public static WinRate Zero => new(0.00m);

    public static Result<WinRate> FromCounts(int winsCount, int resolvedPredictions)
    {
        if (resolvedPredictions < 0)
        {
            return Result<WinRate>.Failure(DomainError.Validation("resolvedPredictions", "Число рассчитанных прогнозов не может быть отрицательным."));
        }

        if (winsCount < 0 || winsCount > resolvedPredictions)
        {
            return Result<WinRate>.Failure(DomainError.Validation("winsCount", "Число побед не может быть отрицательным или превышать число рассчитанных прогнозов."));
        }

        if (resolvedPredictions == 0)
        {
            return Result<WinRate>.Success(Zero);
        }

        var percent = Math.Round((decimal)winsCount * 100m / resolvedPredictions, 2, MidpointRounding.AwayFromZero);
        return Result<WinRate>.Success(new WinRate(percent));
    }

    public override string ToString() => $"{Value:0.00}%";
}

public readonly record struct BrierScore
{
    private BrierScore(decimal value) => Value = value;

    public decimal Value { get; }

    public static BrierScore? Calculate(IEnumerable<(EstimatedProbability Probability, bool IsWin)> samples)
    {
        ArgumentNullException.ThrowIfNull(samples);

        var count = 0;
        var squaredErrorSum = 0m;

        foreach (var (probability, isWin) in samples)
        {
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

    public override string ToString() => Value.ToString("0.0000");
}

public readonly record struct WinStreak
{
    private WinStreak(int current, int max)
    {
        Current = current;
        Max = max;
    }

    public int Current { get; }
    public int Max { get; }

    public static WinStreak Zero => new(0, 0);

    public static Result<WinStreak> Create(int current, int max)
    {
        if (current < 0 || max < 0)
        {
            return Result<WinStreak>.Failure(DomainError.Validation("streak", "Серия побед не может быть отрицательной."));
        }

        if (current > max)
        {
            return Result<WinStreak>.Failure(DomainError.Validation("streak", "Текущая серия побед не может превышать максимальную."));
        }

        return Result<WinStreak>.Success(new WinStreak(current, max));
    }

    public WinStreak RecordOutcome(bool isWin)
    {
        if (!isWin)
        {
            return new WinStreak(0, Max);
        }

        var nextCurrent = checked(Current + 1);
        return new WinStreak(nextCurrent, Math.Max(Max, nextCurrent));
    }
}

public sealed record SettledPredictionSample(
    PredictionId PredictionId,
    bool IsWin,
    EstimatedProbability? EstimatedProbability,
    DateTimeOffset SettledAtUtc);
