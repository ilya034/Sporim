using Sporim.Domain.Primitives.Ids;

namespace Sporim.Domain.Events.Repositories;

public interface IFavoriteEventRepository
{
    Task<FavoriteEvent?> GetAsync(UserId userId, EventId eventId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<EventId>> ListEventIdsByUserAsync(UserId userId, CancellationToken cancellationToken = default);
    Task AddAsync(FavoriteEvent favoriteEvent, CancellationToken cancellationToken = default);
    void Remove(FavoriteEvent favoriteEvent);
}
