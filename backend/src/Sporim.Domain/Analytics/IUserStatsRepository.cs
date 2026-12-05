using Sporim.Domain.Primitives.Ids;

namespace Sporim.Domain.Analytics;

public interface IUserStatsRepository
{
    Task<UserStats?> GetByUserIdAsync(UserId userId, CancellationToken cancellationToken = default);
    Task AddAsync(UserStats stats, CancellationToken cancellationToken = default);
}
