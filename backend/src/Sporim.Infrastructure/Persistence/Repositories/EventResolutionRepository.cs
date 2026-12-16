using Microsoft.EntityFrameworkCore;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Resolution;
using Sporim.Domain.Resolution.Repositories;
using Sporim.Infrastructure.Persistence.Mappers;

namespace Sporim.Infrastructure.Persistence.Repositories;

internal sealed class EventResolutionRepository(SporimDbContext dbContext) : IEventResolutionRepository
{
    public async Task<EventResolution?> GetByEventIdAsync(
        EventId eventId,
        CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Resolutions
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.EventId == eventId.Value, cancellationToken);

        return entity is null ? null : EventResolutionMapper.ToDomain(entity);
    }

    public async Task AddAsync(EventResolution resolution, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resolution);

        var entity = EventResolutionMapper.ToEntity(resolution);
        await dbContext.Resolutions.AddAsync(entity, cancellationToken);
        dbContext.Tracker.TrackDomainEvents(resolution);
    }
}
