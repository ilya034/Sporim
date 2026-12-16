using Sporim.Domain.Events.Enums;

namespace Sporim.Application.Features.ProfileWallet.Queries;

public interface ILeaderboardReadRepository
{
    Task<IReadOnlyList<LeaderboardEntryReadModel>> GetLeaderboardAsync(
        EventCategory? category = null,
        int limit = 50,
        CancellationToken cancellationToken = default);
}
