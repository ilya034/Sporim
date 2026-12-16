using Sporim.Domain.Analytics;

namespace Sporim.Application.Features.ProfileWallet.Queries;

public sealed record LeaderboardEntryReadModel(
    int RankPosition,
    string Username,
    string DisplayName,
    string? AvatarUrl,
    decimal WinRate,
    int WinsCount,
    int TotalResolved,
    PlayerRank Rank);
