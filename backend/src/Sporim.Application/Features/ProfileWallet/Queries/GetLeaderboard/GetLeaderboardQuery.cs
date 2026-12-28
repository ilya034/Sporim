using Sporim.Application.Abstractions.Messaging;

namespace Sporim.Application.Features.ProfileWallet.Queries.GetLeaderboard;

public sealed record GetLeaderboardQuery(
    string? Category = null,
    int? Limit = null) : IQuery<IReadOnlyList<LeaderboardEntryReadModel>>;
