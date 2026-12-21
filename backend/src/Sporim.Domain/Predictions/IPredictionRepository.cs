using Sporim.Domain.Predictions.ValueObjects;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Domain.Predictions;

public interface IPredictionRepository
{
    Task<Prediction?> GetByIdAsync(PredictionId id, CancellationToken cancellationToken = default);
    Task<Prediction?> GetByShortCodeAsync(ShortCode shortCode, CancellationToken cancellationToken = default);

    Task<Prediction?> GetByUserAndEventAsync(UserId userId, EventId eventId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Prediction>> ListByUserAndEventAsync(UserId userId, EventId eventId,
        CancellationToken cancellationToken = default);

    Task<Prediction?> GetByIdempotencyKeyAsync(IdempotencyKey idempotencyKey,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Prediction>> ListByEventAsync(EventId eventId, CancellationToken cancellationToken = default);
    Task<int> CountByUserAsync(UserId userId, CancellationToken cancellationToken = default);
    Task<bool> ExistsForEventAsync(EventId eventId, CancellationToken cancellationToken = default);
    Task AddAsync(Prediction prediction, CancellationToken cancellationToken = default);
}
