using Microsoft.EntityFrameworkCore;
using Sporim.Application.Features.ProfileWallet.Queries;
using Sporim.Domain.Analytics;
using Sporim.Domain.Analytics.Policies;
using Sporim.Domain.Analytics.ValueObjects;
using Sporim.Domain.Events.Enums;
using Sporim.Domain.Predictions.ValueObjects;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;
using Sporim.Infrastructure.Persistence.Entities;

namespace Sporim.Infrastructure.Persistence.ReadRepositories;

internal sealed class UserProfileReadRepository(
    SporimDbContext dbContext,
    IRankPolicy rankPolicy,
    IDateTimeProvider dateTimeProvider) : IUserProfileReadRepository
{
    private static readonly UserStatsReadModel DefaultStats = new(0, 0, 0, 0m, null, 0, 0, PlayerRank.Novice);

    public Task<UserProfileReadModel?> GetProfileByUserIdAsync(
        UserId userId,
        CancellationToken cancellationToken = default)
    {
        return LoadProfileAsync(
            dbContext.Users.AsNoTracking().Where(u => u.Id == userId.Value),
            portfolioMode: false,
            includePrivateFields: true,
            cancellationToken);
    }

    public Task<UserProfileReadModel?> GetPublicProfileByUsernameAsync(
        string username,
        bool portfolioMode = false,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            return Task.FromResult<UserProfileReadModel?>(null);
        }

        var normalizedUsername = username.Trim().ToLowerInvariant();
        return LoadProfileAsync(
            dbContext.Users.AsNoTracking().Where(u => u.Username == normalizedUsername),
            portfolioMode,
            includePrivateFields: false,
            cancellationToken);
    }

    private async Task<UserProfileReadModel?> LoadProfileAsync(
        IQueryable<UserEntity> userQuery,
        bool portfolioMode,
        bool includePrivateFields,
        CancellationToken cancellationToken)
    {
        var row = await userQuery
            .Select(u => new
            {
                u.Id,
                u.Username,
                u.DisplayName,
                u.AvatarUrl,
                u.Email,
                u.MarketAndResultNotificationsEnabled,
                u.Role,
                u.CreatedAtUtc,
                Balance = u.Wallet != null ? u.Wallet.Balance : 0L,
                Stats = u.Stats == null
                    ? null
                    : new UserStatsReadModel(
                        u.Stats.TotalPredictions,
                        u.Stats.ResolvedPredictions,
                        u.Stats.WinsCount,
                        u.Stats.WinRate,
                        u.Stats.BrierScore,
                        u.Stats.CurrentStreak,
                        u.Stats.MaxStreak,
                        u.Stats.Rank)
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return null;
        }

        var stats = portfolioMode
            ? await CalculateCategoryStatsAsync(new UserId(row.Id), EventCategory.Macro, cancellationToken)
            : row.Stats ?? DefaultStats;

        return new UserProfileReadModel(
            new UserId(row.Id),
            row.Username,
            row.DisplayName,
            row.AvatarUrl,
            row.Role,
            row.Balance,
            stats,
            row.CreatedAtUtc,
            Email: includePrivateFields ? row.Email : null,
            NotificationsEnabled: includePrivateFields ? row.MarketAndResultNotificationsEnabled : null);
    }

    private async Task<UserStatsReadModel> CalculateCategoryStatsAsync(
        UserId userId,
        EventCategory category,
        CancellationToken cancellationToken)
    {
        var totalPredictions = await dbContext.Predictions
            .AsNoTracking()
            .CountAsync(
                p => p.UserId == userId.Value && p.CanceledAtUtc == null && p.Event!.Category == category,
                cancellationToken);

        var settled = await dbContext.PredictionSettlements
            .AsNoTracking()
            .Where(s => s.UserId == userId.Value && s.Event!.Category == category)
            .OrderBy(s => s.SettledAtUtc)
            .ThenBy(s => s.PredictionId)
            .Select(s => new
            {
                s.PredictionId,
                s.IsWin,
                s.SettledAtUtc,
                s.Prediction!.EstimatedProbability
            })
            .ToListAsync(cancellationToken);

        var samples = new List<SettledPredictionSample>(settled.Count);
        foreach (var item in settled)
        {
            EstimatedProbability? probability = null;
            if (item.EstimatedProbability.HasValue)
            {
                var probResult = EstimatedProbability.Create(item.EstimatedProbability.Value);
                if (probResult.IsSuccess)
                {
                    probability = probResult.Value;
                }
            }

            samples.Add(new SettledPredictionSample(
                new PredictionId(item.PredictionId),
                item.IsWin,
                probability,
                item.SettledAtUtc));
        }

        var now = dateTimeProvider.UtcNow;
        var calculated = UserStats.CreateInitial(userId, now).Value;
        var recalculateResult = calculated.Recalculate(
            Math.Max(totalPredictions, samples.Count),
            samples,
            rankPolicy,
            now);

        if (recalculateResult.IsFailure)
        {
            return DefaultStats;
        }

        return new UserStatsReadModel(
            calculated.TotalPredictions,
            calculated.ResolvedPredictions,
            calculated.WinsCount,
            calculated.WinRate.Value,
            calculated.BrierScore?.Value,
            calculated.Streak.Current,
            calculated.Streak.Max,
            calculated.Rank);
    }
}
