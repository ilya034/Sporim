using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Sporim.Domain.Predictions;
using Sporim.Domain.Predictions.ValueObjects;
using Sporim.Domain.Primitives.Ids;
using Sporim.Infrastructure.Persistence.Entities;
using Sporim.Infrastructure.Persistence.Mappers;

namespace Sporim.Infrastructure.Persistence.Repositories;

internal sealed class PredictionRepository(SporimDbContext dbContext) : IPredictionRepository
{
    public Task<Prediction?> GetByIdAsync(PredictionId id, CancellationToken cancellationToken = default)
    {
        return FindFirstAsync(p => p.Id == id.Value, cancellationToken);
    }

    public Task<Prediction?> GetByShortCodeAsync(ShortCode shortCode, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(shortCode);
        return FindFirstAsync(p => p.ShortCode == shortCode.Value, cancellationToken);
    }

    public Task<Prediction?> GetByUserAndEventAsync(
        UserId userId,
        EventId eventId,
        CancellationToken cancellationToken = default)
    {
        return FindFirstAsync(p => p.UserId == userId.Value && p.EventId == eventId.Value, cancellationToken);
    }

    public Task<Prediction?> GetByIdempotencyKeyAsync(
        IdempotencyKey idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        return FindFirstAsync(p => p.IdempotencyKey == idempotencyKey.Value, cancellationToken);
    }

    public async Task<IReadOnlyList<Prediction>> ListByEventAsync(
        EventId eventId,
        CancellationToken cancellationToken = default)
    {
        var entities = await dbContext.Predictions
            .AsNoTracking()
            .Where(p => p.EventId == eventId.Value)
            .OrderBy(p => p.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return entities.Select(PredictionMapper.ToDomain).ToList().AsReadOnly();
    }

    public Task<bool> ExistsForEventAsync(EventId eventId, CancellationToken cancellationToken = default)
    {
        return dbContext.Predictions
            .AsNoTracking()
            .AnyAsync(p => p.EventId == eventId.Value, cancellationToken);
    }

    public async Task AddAsync(Prediction prediction, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(prediction);

        var entity = PredictionMapper.ToEntity(prediction);
        await dbContext.Predictions.AddAsync(entity, cancellationToken);
        dbContext.Tracker.TrackDomainEvents(prediction);
    }

    private async Task<Prediction?> FindFirstAsync(
        Expression<Func<PredictionEntity, bool>> predicate,
        CancellationToken cancellationToken)
    {
        var entity = await dbContext.Predictions
            .AsNoTracking()
            .FirstOrDefaultAsync(predicate, cancellationToken);

        return entity is null ? null : PredictionMapper.ToDomain(entity);
    }
}
