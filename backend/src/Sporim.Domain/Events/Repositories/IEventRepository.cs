using Sporim.Domain.Events.ValueObjects;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Domain.Events.Repositories;

public interface IEventRepository
{
    Task<PredictionEvent?> GetByIdAsync(EventId id, CancellationToken cancellationToken = default);
    Task<PredictionEvent?> GetBySlugAsync(EventSlug slug, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PredictionEvent>> ListOpenWithExpiredDeadlineAsync(
        DateTimeOffset utcNow,
        int batchSize = 100,
        CancellationToken cancellationToken = default);

    Task AddAsync(PredictionEvent predictionEvent, CancellationToken cancellationToken = default);
    void Remove(PredictionEvent predictionEvent);
}
