using Sporim.Domain.Primitives;

namespace Sporim.Domain.Analytics;

public interface IUserStatsRepository
{
    Task<UserStats?> GetByUserIdAsync(UserId userId, CancellationToken cancellationToken = default);
    Task AddAsync(UserStats stats, CancellationToken cancellationToken = default);
}
