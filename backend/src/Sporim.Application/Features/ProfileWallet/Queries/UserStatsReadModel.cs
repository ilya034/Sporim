using Sporim.Domain.Analytics;

namespace Sporim.Application.Features.ProfileWallet.Queries;

public sealed record UserStatsReadModel(
    int TotalPredictions,
    int ResolvedPredictions,
    int WinsCount,
    decimal WinRate,
    decimal? BrierScore,
    int CurrentStreak,
    int MaxStreak,
    PlayerRank Rank);
