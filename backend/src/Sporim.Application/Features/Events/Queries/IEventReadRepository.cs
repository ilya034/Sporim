using Sporim.Application.Common.Pagination;
using Sporim.Domain.Events.Enums;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Application.Features.Events.Queries;

public interface IEventReadRepository
{
    Task<PagedResult<EventCardReadModel>> GetCatalogAsync(
        EventCatalogFilter filter,
        UserId? currentUserId,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default);

    Task<EventDetailsReadModel?> GetDetailsByIdAsync(
        EventId eventId,
        UserId? currentUserId,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<EventDetailsReadModel>> ListForModerationAsync(
        EventStatus? status,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default);
}
