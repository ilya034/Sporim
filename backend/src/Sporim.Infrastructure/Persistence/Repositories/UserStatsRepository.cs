using Microsoft.EntityFrameworkCore;
using Sporim.Domain.Analytics;
using Sporim.Domain.Primitives.Ids;
using Sporim.Infrastructure.Persistence.Mappers;

namespace Sporim.Infrastructure.Persistence.Repositories;

internal sealed class UserStatsRepository(SporimDbContext dbContext) : IUserStatsRepository
{
    public async Task<UserStats?> GetByUserIdAsync(UserId userId, CancellationToken cancellationToken = default)
    {
        if (dbContext.Tracker.UserStats.TryGet(userId, out var cached))
        {
            return cached;
        }

        var entity = await dbContext.UserStats
            .FirstOrDefaultAsync(s => s.UserId == userId.Value, cancellationToken);

        if (entity is null)
        {
            return null;
        }

        var countedIds = await dbContext.Predictions
            .AsNoTracking()
            .Where(p => p.UserId == userId.Value)
            .Select(p => p.Id)
            .ToListAsync(cancellationToken);

        var stats = UserStatsMapper.ToDomain(entity, countedIds.Select(id => new PredictionId(id)));
        return dbContext.Tracker.TrackUserStats(stats, entity);
    }

    public async Task AddAsync(UserStats stats, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stats);

        var entity = UserStatsMapper.ToEntity(stats);
        await dbContext.UserStats.AddAsync(entity, cancellationToken);
        dbContext.Tracker.TrackUserStats(stats, entity);
    }
}
