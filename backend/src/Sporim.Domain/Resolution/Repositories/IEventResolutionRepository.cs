using Sporim.Domain.Primitives.Ids;

namespace Sporim.Domain.Resolution.Repositories;

public interface IEventResolutionRepository
{
    Task<EventResolution?> GetByEventIdAsync(EventId eventId, CancellationToken cancellationToken = default);
    Task AddAsync(EventResolution resolution, CancellationToken cancellationToken = default);
}
