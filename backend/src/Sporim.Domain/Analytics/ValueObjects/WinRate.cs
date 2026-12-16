using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Analytics.ValueObjects;

public readonly record struct WinRate
{
    private WinRate(decimal value)
    {
        Value = value;
    }

    public decimal Value { get; }

    public static WinRate Zero => new(0.00m);

    public static WinRate Rehydrate(decimal value)
    {
        if (value is < 0m or > 100m)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Винрейт должен быть в диапазоне от 0 до 100.");
        }

        return new WinRate(Math.Round(value, 2, MidpointRounding.AwayFromZero));
    }

    public static Result<WinRate> FromCounts(int winsCount, int resolvedPredictions)
    {
        if (resolvedPredictions < 0)
        {
            return Result<WinRate>.Failure(DomainError.Validation("resolvedPredictions",
                "Число рассчитанных прогнозов не может быть отрицательным."));
        }

        if (winsCount < 0 || winsCount > resolvedPredictions)
        {
            return Result<WinRate>.Failure(DomainError.Validation("winsCount",
                "Число побед не может быть отрицательным или превышать число рассчитанных прогнозов."));
        }

        if (resolvedPredictions == 0)
        {
            return Result<WinRate>.Success(Zero);
        }

        var percent = Math.Round(winsCount * 100m / resolvedPredictions, 2, MidpointRounding.AwayFromZero);
        return Result<WinRate>.Success(new WinRate(percent));
    }

    public override string ToString()
    {
        return $"{Value:0.00}%";
    }
}
