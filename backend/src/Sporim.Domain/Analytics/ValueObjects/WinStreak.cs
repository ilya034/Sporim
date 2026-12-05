using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Analytics.ValueObjects;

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
            return Result<WinStreak>.Failure(DomainError.Validation("streak",
                "Серия побед не может быть отрицательной."));
        }

        if (current > max)
        {
            return Result<WinStreak>.Failure(DomainError.Validation("streak",
                "Текущая серия побед не может превышать максимальную."));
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
