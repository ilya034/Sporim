using Microsoft.EntityFrameworkCore;
using Sporim.Domain.Events;
using Sporim.Domain.Events.Repositories;
using Sporim.Domain.Primitives.Ids;
using Sporim.Infrastructure.Persistence.Entities;
using Sporim.Infrastructure.Persistence.Mappers;

namespace Sporim.Infrastructure.Persistence.Repositories;

internal sealed class FavoriteEventRepository(SporimDbContext dbContext) : IFavoriteEventRepository
{
    public async Task<FavoriteEvent?> GetAsync(
        UserId userId,
        EventId eventId,
        CancellationToken cancellationToken = default)
    {
        var local = dbContext.FavoriteEvents.Local
            .FirstOrDefault(f => f.UserId == userId.Value && f.EventId == eventId.Value);

        if (local is not null)
        {
            return dbContext.Entry(local).State == EntityState.Deleted
                ? null
                : FavoriteEventMapper.ToDomain(local);
        }

        var entity = await dbContext.FavoriteEvents
            .FirstOrDefaultAsync(
                f => f.UserId == userId.Value && f.EventId == eventId.Value,
                cancellationToken);

        return entity is null ? null : FavoriteEventMapper.ToDomain(entity);
    }

    public async Task<IReadOnlyList<EventId>> ListEventIdsByUserAsync(
        UserId userId,
        CancellationToken cancellationToken = default)
    {
        var ids = await dbContext.FavoriteEvents
            .AsNoTracking()
            .Where(f => f.UserId == userId.Value)
            .OrderByDescending(f => f.CreatedAtUtc)
            .Select(f => f.EventId)
            .ToListAsync(cancellationToken);

        return ids.Select(id => new EventId(id)).ToList().AsReadOnly();
    }

    public async Task AddAsync(FavoriteEvent favoriteEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(favoriteEvent);

        var entity = FavoriteEventMapper.ToEntity(favoriteEvent);
        await dbContext.FavoriteEvents.AddAsync(entity, cancellationToken);
        dbContext.Tracker.TrackDomainEvents(favoriteEvent);
    }

    public void Remove(FavoriteEvent favoriteEvent)
    {
        ArgumentNullException.ThrowIfNull(favoriteEvent);

        dbContext.Tracker.UntrackDomainEvents(favoriteEvent);

        var tracked = dbContext.FavoriteEvents.Local
            .FirstOrDefault(f => f.Id == favoriteEvent.Id.Value);

        if (tracked is not null)
        {
            dbContext.FavoriteEvents.Remove(tracked);
            return;
        }

        var stub = new FavoriteEventEntity { Id = favoriteEvent.Id.Value };
        dbContext.FavoriteEvents.Attach(stub);
        dbContext.FavoriteEvents.Remove(stub);
    }
}
