using Microsoft.EntityFrameworkCore;
using Sporim.Domain.Events;
using Sporim.Domain.Events.Enums;
using Sporim.Domain.Events.Repositories;
using Sporim.Domain.Events.ValueObjects;
using Sporim.Domain.Primitives.Ids;
using Sporim.Infrastructure.Persistence.Entities;
using Sporim.Infrastructure.Persistence.Mappers;

namespace Sporim.Infrastructure.Persistence.Repositories;

internal sealed class EventRepository(SporimDbContext dbContext) : IEventRepository
{
    public async Task<PredictionEvent?> GetByIdAsync(EventId id, CancellationToken cancellationToken = default)
    {
        if (dbContext.Tracker.Events.TryGet(id, out var cached))
        {
            return cached;
        }

        var entity = await dbContext.Events
            .Include(e => e.Outcomes)
            .FirstOrDefaultAsync(e => e.Id == id.Value, cancellationToken);

        return MapAndTrack(entity);
    }

    public async Task<PredictionEvent?> GetBySlugAsync(EventSlug slug, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(slug);

        if (dbContext.Tracker.Events.TryFind(e => e.Slug == slug, out var cached))
        {
            return cached;
        }

        var entity = await dbContext.Events
            .Include(e => e.Outcomes)
            .FirstOrDefaultAsync(e => e.Slug == slug.Value, cancellationToken);

        return MapAndTrack(entity, expectedPredicate: e => e.Slug == slug);
    }

    public async Task<IReadOnlyList<PredictionEvent>> ListOpenWithExpiredDeadlineAsync(
        DateTimeOffset utcNow,
        int batchSize = 100,
        CancellationToken cancellationToken = default)
    {
        var normalizedNow = utcNow.ToUniversalTime();
        var normalizedBatchSize = batchSize < 1 ? 100 : Math.Min(batchSize, 500);

        var entities = await dbContext.Events
            .Include(e => e.Outcomes)
            .Where(e => e.Status == EventStatus.Open && e.AcceptUntilUtc <= normalizedNow)
            .OrderBy(e => e.AcceptUntilUtc)
            .Take(normalizedBatchSize)
            .ToListAsync(cancellationToken);

        var result = new List<PredictionEvent>(entities.Count);
        foreach (var entity in entities)
        {
            var domainEvent = MapAndTrack(entity);
            if (domainEvent is not null)
            {
                result.Add(domainEvent);
            }
        }

        return result.AsReadOnly();
    }

    public async Task AddAsync(PredictionEvent predictionEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(predictionEvent);

        var entity = EventMapper.ToEntity(predictionEvent);
        await dbContext.Events.AddAsync(entity, cancellationToken);
        dbContext.Tracker.TrackEvent(predictionEvent, entity);
    }

    public void Remove(PredictionEvent predictionEvent)
    {
        ArgumentNullException.ThrowIfNull(predictionEvent);

        var trackedEntity = dbContext.Tracker.UntrackEvent(predictionEvent.Id)
            ?? dbContext.Events.Local.FirstOrDefault(e => e.Id == predictionEvent.Id.Value);

        if (trackedEntity is not null)
        {
            dbContext.Events.Remove(trackedEntity);
            return;
        }

        var stub = new EventEntity { Id = predictionEvent.Id.Value };
        dbContext.Events.Attach(stub);
        dbContext.Events.Remove(stub);
    }

    private PredictionEvent? MapAndTrack(EventEntity? entity, Func<PredictionEvent, bool>? expectedPredicate = null)
    {
        if (entity is null)
        {
            return null;
        }

        var eventId = new EventId(entity.Id);
        if (dbContext.Tracker.Events.TryGet(eventId, out var cached))
        {
            return expectedPredicate is null || expectedPredicate(cached) ? cached : null;
        }

        var domainEvent = EventMapper.ToDomain(entity);
        return dbContext.Tracker.TrackEvent(domainEvent, entity);
    }
}
