using Microsoft.EntityFrameworkCore;
using Sporim.Application.Features.ProfileWallet.Queries;
using Sporim.Domain.Analytics.Policies;
using Sporim.Domain.Analytics.ValueObjects;
using Sporim.Domain.Events.Enums;

namespace Sporim.Infrastructure.Persistence.ReadRepositories;

internal sealed class LeaderboardReadRepository(
    SporimDbContext dbContext,
    IRankPolicy rankPolicy) : ILeaderboardReadRepository
{
    private const int DefaultLimit = 50;
    private const int MaxLimit = 200;

    public async Task<IReadOnlyList<LeaderboardEntryReadModel>> GetLeaderboardAsync(
        EventCategory? category = null,
        int limit = DefaultLimit,
        CancellationToken cancellationToken = default)
    {
        var normalizedLimit = limit < 1 ? DefaultLimit : Math.Min(limit, MaxLimit);

        if (!category.HasValue)
        {
            var rows = await dbContext.UserStats
                .AsNoTracking()
                .Where(s => s.ResolvedPredictions > 0)
                .OrderByDescending(s => s.WinRate)
                .ThenByDescending(s => s.WinsCount)
                .ThenByDescending(s => s.ResolvedPredictions)
                .Take(normalizedLimit)
                .Select(s => new
                {
                    Username = s.User!.Username,
                    DisplayName = s.User.DisplayName,
                    AvatarUrl = s.User.AvatarUrl,
                    s.WinRate,
                    s.WinsCount,
                    s.ResolvedPredictions,
                    s.Rank
                })
                .ToListAsync(cancellationToken);

            return rows
                .Select((r, index) => new LeaderboardEntryReadModel(
                    index + 1,
                    r.Username,
                    r.DisplayName,
                    r.AvatarUrl,
                    r.WinRate,
                    r.WinsCount,
                    r.ResolvedPredictions,
                    r.Rank))
                .ToList()
                .AsReadOnly();
        }

        var topGrouped = await dbContext.PredictionSettlements
            .AsNoTracking()
            .Where(s => s.Event!.Category == category.Value)
            .GroupBy(s => new { s.UserId, s.User!.Username, s.User.DisplayName, s.User.AvatarUrl })
            .Select(g => new
            {
                g.Key.Username,
                g.Key.DisplayName,
                g.Key.AvatarUrl,
                TotalResolved = g.Count(),
                WinsCount = g.Count(x => x.IsWin)
            })
            .OrderByDescending(x => (decimal)x.WinsCount / x.TotalResolved)
            .ThenByDescending(x => x.WinsCount)
            .ThenByDescending(x => x.TotalResolved)
            .Take(normalizedLimit)
            .ToListAsync(cancellationToken);

        return topGrouped
            .Select((g, index) =>
            {
                var winRate = WinRate.FromCounts(g.WinsCount, g.TotalResolved).Value;
                var rank = rankPolicy.Evaluate(g.TotalResolved, winRate);
                return new LeaderboardEntryReadModel(
                    index + 1,
                    g.Username,
                    g.DisplayName,
                    g.AvatarUrl,
                    winRate.Value,
                    g.WinsCount,
                    g.TotalResolved,
                    rank);
            })
            .ToList()
            .AsReadOnly();
    }
}
