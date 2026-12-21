using Microsoft.EntityFrameworkCore;
using Sporim.Domain.Predictions;
using Sporim.Domain.Predictions.ValueObjects;
using Sporim.Domain.Primitives.Ids;
using Sporim.Infrastructure.Persistence.Entities;
using Sporim.Infrastructure.Persistence.Mappers;

namespace Sporim.Infrastructure.Persistence.Repositories;

internal sealed class PredictionRepository(SporimDbContext dbContext) : IPredictionRepository
{
    public async Task<Prediction?> GetByIdAsync(PredictionId id, CancellationToken cancellationToken = default)
    {
        if (dbContext.Tracker.Predictions.TryGet(id, out var cached))
        {
            return cached;
        }

        var entity = await dbContext.Predictions
            .FirstOrDefaultAsync(p => p.Id == id.Value, cancellationToken);

        return MapAndTrack(entity);
    }

    public async Task<Prediction?> GetByShortCodeAsync(ShortCode shortCode, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(shortCode);

        if (dbContext.Tracker.Predictions.TryFind(p => p.ShortCode == shortCode, out var cached))
        {
            return cached;
        }

        var entity = await dbContext.Predictions
            .FirstOrDefaultAsync(p => p.ShortCode == shortCode.Value, cancellationToken);

        return MapAndTrack(entity);
    }

    public async Task<Prediction?> GetByUserAndEventAsync(
        UserId userId,
        EventId eventId,
        CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Predictions
            .Where(p => p.UserId == userId.Value && p.EventId == eventId.Value)
            .OrderByDescending(p => p.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        return MapAndTrack(entity);
    }

    public async Task<IReadOnlyList<Prediction>> ListByUserAndEventAsync(
        UserId userId,
        EventId eventId,
        CancellationToken cancellationToken = default)
    {
        var entities = await dbContext.Predictions
            .Where(p => p.UserId == userId.Value && p.EventId == eventId.Value)
            .OrderByDescending(p => p.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return entities.Select(entity => MapAndTrack(entity)!).ToList().AsReadOnly();
    }

    public async Task<Prediction?> GetByIdempotencyKeyAsync(
        IdempotencyKey idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        if (dbContext.Tracker.Predictions.TryFind(p => p.IdempotencyKey == idempotencyKey, out var cached))
        {
            return cached;
        }

        var entity = await dbContext.Predictions
            .FirstOrDefaultAsync(p => p.IdempotencyKey == idempotencyKey.Value, cancellationToken);

        return MapAndTrack(entity);
    }

    public async Task<IReadOnlyList<Prediction>> ListByEventAsync(
        EventId eventId,
        CancellationToken cancellationToken = default)
    {
        var entities = await dbContext.Predictions
            .Where(p => p.EventId == eventId.Value)
            .OrderBy(p => p.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return entities.Select(entity => MapAndTrack(entity)!).ToList().AsReadOnly();
    }

    public Task<int> CountByUserAsync(UserId userId, CancellationToken cancellationToken = default)
    {
        return dbContext.Predictions
            .AsNoTracking()
            .CountAsync(p => p.UserId == userId.Value, cancellationToken);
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
        dbContext.Tracker.TrackPrediction(prediction, entity);
    }

    private Prediction? MapAndTrack(PredictionEntity? entity)
    {
        if (entity is null)
        {
            return null;
        }

        var id = new PredictionId(entity.Id);
        if (dbContext.Tracker.Predictions.TryGet(id, out var cached))
        {
            return cached;
        }

        var prediction = PredictionMapper.ToDomain(entity);
        return dbContext.Tracker.TrackPrediction(prediction, entity);
    }
}
