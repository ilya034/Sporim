using Sporim.Domain.Analytics;
using Sporim.Domain.Analytics.ValueObjects;
using Sporim.Domain.Primitives.Ids;
using Sporim.Infrastructure.Persistence.Entities;

namespace Sporim.Infrastructure.Persistence.Mappers;

internal static class UserStatsMapper
{
    public static UserStatsEntity ToEntity(UserStats stats)
    {
        return new UserStatsEntity
        {
            UserId = stats.UserId.Value,
            TotalPredictions = stats.TotalPredictions,
            ResolvedPredictions = stats.ResolvedPredictions,
            WinsCount = stats.WinsCount,
            WinRate = stats.WinRate.Value,
            BrierScore = stats.BrierScore?.Value,
            CurrentStreak = stats.Streak.Current,
            MaxStreak = stats.Streak.Max,
            Rank = stats.Rank,
            UpdatedAtUtc = stats.UpdatedAtUtc
        };
    }

    public static void ApplyToEntity(UserStats stats, UserStatsEntity entity)
    {
        entity.TotalPredictions = stats.TotalPredictions;
        entity.ResolvedPredictions = stats.ResolvedPredictions;
        entity.WinsCount = stats.WinsCount;
        entity.WinRate = stats.WinRate.Value;
        entity.BrierScore = stats.BrierScore?.Value;
        entity.CurrentStreak = stats.Streak.Current;
        entity.MaxStreak = stats.Streak.Max;
        entity.Rank = stats.Rank;
        entity.UpdatedAtUtc = stats.UpdatedAtUtc;
    }

    public static UserStats ToDomain(UserStatsEntity entity, IEnumerable<PredictionId>? countedPredictionIds = null)
    {
        var winRate = WinRate.Rehydrate(entity.WinRate);
        var brierScore = entity.BrierScore.HasValue
            ? BrierScore.Rehydrate(entity.BrierScore.Value)
            : (BrierScore?)null;
        var streak = RehydrationGuard.Unwrap(
            WinStreak.Create(entity.CurrentStreak, entity.MaxStreak),
            nameof(entity.CurrentStreak));

        return UserStats.Rehydrate(
            new UserId(entity.UserId),
            entity.TotalPredictions,
            entity.ResolvedPredictions,
            entity.WinsCount,
            winRate,
            brierScore,
            streak,
            entity.Rank,
            entity.UpdatedAtUtc,
            countedPredictionIds);
    }
}
