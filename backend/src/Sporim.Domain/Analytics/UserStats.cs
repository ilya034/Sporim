using Sporim.Domain.Analytics.Policies;
using Sporim.Domain.Analytics.ValueObjects;
using Sporim.Domain.Predictions.ValueObjects;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Analytics;

public sealed class UserStats : AggregateRoot<UserId>
{
    private readonly HashSet<PredictionId> _countedPredictionIds = [];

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
            return Result<UserStats>.Failure(DomainError.Validation("userId",
                "Идентификатор пользователя не может быть пустым."));
        }

        return Result<UserStats>.Success(new UserStats(
            userId,
            0,
            0,
            0,
            WinRate.Zero,
            null,
            WinStreak.Zero,
            PlayerRank.Novice,
            utcNow));
    }

    public static UserStats Rehydrate(
        UserId userId,
        int totalPredictions,
        int resolvedPredictions,
        int winsCount,
        WinRate winRate,
        BrierScore? brierScore,
        WinStreak streak,
        PlayerRank rank,
        DateTimeOffset updatedAtUtc,
        IEnumerable<PredictionId>? countedPredictionIds = null)
    {
        if (userId.IsEmpty)
        {
            throw new ArgumentException("Идентификатор пользователя не может быть пустым.", nameof(userId));
        }

        if (totalPredictions < 0 || resolvedPredictions < 0 || winsCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalPredictions),
                "Счётчики статистики не могут быть отрицательными.");
        }

        if (totalPredictions < resolvedPredictions || resolvedPredictions < winsCount)
        {
            throw new ArgumentException("Нарушена согласованность счётчиков статистики пользователя.");
        }

        if (brierScore.HasValue && !brierScore.Value.IsValid)
        {
            throw new ArgumentOutOfRangeException(nameof(brierScore), "Brier Score должен быть в диапазоне от 0 до 1.");
        }

        if (!Enum.IsDefined(rank))
        {
            throw new ArgumentOutOfRangeException(nameof(rank), "Указан неизвестный ранг игрока.");
        }

        var stats = new UserStats(
            userId,
            totalPredictions,
            resolvedPredictions,
            winsCount,
            winRate,
            brierScore,
            streak,
            rank,
            updatedAtUtc);

        if (countedPredictionIds is not null)
        {
            stats._countedPredictionIds.UnionWith(countedPredictionIds.Where(id => !id.IsEmpty));
        }

        return stats;
    }

    public Result RecordPredictionPlaced(PredictionId predictionId, DateTimeOffset utcNow)
    {
        if (predictionId.IsEmpty)
        {
            return Result.Failure(DomainError.Validation(
                "predictionId",
                "Идентификатор прогноза не может быть пустым."));
        }

        if (!_countedPredictionIds.Add(predictionId))
        {
            return Result.Success();
        }

        TotalPredictions = checked(TotalPredictions + 1);
        UpdatedAtUtc = utcNow.ToUniversalTime();
        return Result.Success();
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

        var seenIds = new HashSet<PredictionId>(resolvedSamples.Count);
        foreach (var sample in resolvedSamples)
        {
            if (sample is null)
            {
                return Result.Failure(DomainError.Validation(
                    "resolvedSamples",
                    "Список рассчитанных прогнозов не может содержать пустые элементы."));
            }

            if (sample.PredictionId.IsEmpty)
            {
                return Result.Failure(DomainError.Validation(
                    "predictionId",
                    "Идентификатор прогноза в выборке статистики не может быть пустым."));
            }

            if (!seenIds.Add(sample.PredictionId))
            {
                return Result.Failure(DomainError.Validation(
                    "resolvedSamples",
                    $"Прогноз {sample.PredictionId} дублируется в выборке статистики."));
            }

            if (sample.EstimatedProbability.HasValue && !sample.EstimatedProbability.Value.IsValid)
            {
                return Result.Failure(DomainError.Validation(
                    "estimatedProbability",
                    $"Оценка вероятности должна быть в диапазоне от {EstimatedProbability.MinValue} до {EstimatedProbability.MaxValue}."));
            }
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

        _countedPredictionIds.UnionWith(seenIds);
        TotalPredictions = totalPredictions;
        ResolvedPredictions = orderedSamples.Count;
        WinsCount = winsCount;
        WinRate = winRateResult.Value;
        BrierScore = ValueObjects.BrierScore.Calculate(brierInputs);
        Streak = streak;
        Rank = rankPolicy.Evaluate(ResolvedPredictions, WinRate);
        UpdatedAtUtc = utcNow.ToUniversalTime();

        return Result.Success();
    }
}
