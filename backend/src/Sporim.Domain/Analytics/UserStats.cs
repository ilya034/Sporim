using Sporim.Domain.Predictions;
using Sporim.Domain.Primitives;

namespace Sporim.Domain.Analytics;

public sealed class UserStats : AggregateRoot<UserId>
{
    private UserStats(
        UserId userId,
        int totalPredictions,
        int resolvedPredictions,
        int winsCount,
        WinRate winRate,
        BrierScore? brierScore,
        WinStreak streak,
        PlayerRank rank,
        DateTimeOffset updatedAtUtc)
        : base(userId)
    {
        TotalPredictions = totalPredictions;
        ResolvedPredictions = resolvedPredictions;
        WinsCount = winsCount;
        WinRate = winRate;
        BrierScore = brierScore;
        Streak = streak;
        Rank = rank;
        UpdatedAtUtc = updatedAtUtc.ToUniversalTime();
    }

    public UserId UserId => Id;
    public int TotalPredictions { get; private set; }
    public int ResolvedPredictions { get; private set; }
    public int WinsCount { get; private set; }
    public WinRate WinRate { get; private set; }
    public BrierScore? BrierScore { get; private set; }
    public WinStreak Streak { get; private set; }
    public PlayerRank Rank { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public static Result<UserStats> CreateInitial(UserId userId, DateTimeOffset utcNow)
    {
        if (userId.IsEmpty)
        {
            return Result<UserStats>.Failure(DomainError.Validation("userId", "Идентификатор пользователя не может быть пустым."));
        }

        return Result<UserStats>.Success(new UserStats(
            userId,
            totalPredictions: 0,
            resolvedPredictions: 0,
            winsCount: 0,
            WinRate.Zero,
            brierScore: null,
            WinStreak.Zero,
            PlayerRank.Novice,
            utcNow));
    }

    public void RecordPredictionPlaced(DateTimeOffset utcNow)
    {
        TotalPredictions = checked(TotalPredictions + 1);
        UpdatedAtUtc = utcNow.ToUniversalTime();
    }

    public Result Recalculate(
        int totalPredictions,
        IReadOnlyCollection<SettledPredictionSample> resolvedSamples,
        IRankPolicy rankPolicy,
        DateTimeOffset utcNow)
    {
        ArgumentNullException.ThrowIfNull(resolvedSamples);
        ArgumentNullException.ThrowIfNull(rankPolicy);

        if (totalPredictions < resolvedSamples.Count)
        {
            return Result.Failure(DomainError.Validation(
                "totalPredictions",
                "Общее число прогнозов не может быть меньше числа рассчитанных прогнозов."));
        }

        var orderedSamples = resolvedSamples
            .OrderBy(s => s.SettledAtUtc)
            .ThenBy(s => s.PredictionId.Value)
            .ToList();

        var winsCount = 0;
        var streak = WinStreak.Zero;
        var brierInputs = new List<(EstimatedProbability Probability, bool IsWin)>();

        foreach (var sample in orderedSamples)
        {
            if (sample.IsWin)
            {
                winsCount++;
            }

            streak = streak.RecordOutcome(sample.IsWin);

            if (sample.EstimatedProbability.HasValue)
            {
                brierInputs.Add((sample.EstimatedProbability.Value, sample.IsWin));
            }
        }

        var winRateResult = WinRate.FromCounts(winsCount, orderedSamples.Count);
        if (winRateResult.IsFailure)
        {
            return Result.Failure(winRateResult.Error!);
        }

        TotalPredictions = totalPredictions;
        ResolvedPredictions = orderedSamples.Count;
        WinsCount = winsCount;
        WinRate = winRateResult.Value;
        BrierScore = Analytics.BrierScore.Calculate(brierInputs);
        Streak = streak;
        Rank = rankPolicy.Evaluate(ResolvedPredictions, WinRate);
        UpdatedAtUtc = utcNow.ToUniversalTime();

        return Result.Success();
    }
}
