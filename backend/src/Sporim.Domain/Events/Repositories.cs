using Sporim.Domain.Primitives;

namespace Sporim.Domain.Events;

public interface IEventRepository
{
    Task<PredictionEvent?> GetByIdAsync(EventId id, CancellationToken cancellationToken = default);
    Task<PredictionEvent?> GetBySlugAsync(EventSlug slug, CancellationToken cancellationToken = default);
    Task AddAsync(PredictionEvent predictionEvent, CancellationToken cancellationToken = default);
    void Remove(PredictionEvent predictionEvent);
}

public interface IFavoriteEventRepository
{
    Task<FavoriteEvent?> GetAsync(UserId userId, EventId eventId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<EventId>> ListEventIdsByUserAsync(UserId userId, CancellationToken cancellationToken = default);
    Task AddAsync(FavoriteEvent favoriteEvent, CancellationToken cancellationToken = default);
    void Remove(FavoriteEvent favoriteEvent);
}
