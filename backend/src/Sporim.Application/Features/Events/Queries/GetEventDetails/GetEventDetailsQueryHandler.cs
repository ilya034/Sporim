using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Abstractions.Security;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Application.Features.Events.Queries.GetEventDetails;

public sealed class GetEventDetailsQueryHandler(
    IEventReadRepository eventReadRepository,
    ICurrentUserContext currentUserContext,
    IDateTimeProvider dateTimeProvider)
    : IQueryHandler<GetEventDetailsQuery, EventDetailsReadModel>
{
    public async Task<Result<EventDetailsReadModel>> HandleAsync(
        GetEventDetailsQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.EventId.IsEmpty)
        {
            return Result<EventDetailsReadModel>.Failure(DomainError.EventNotFound());
        }

        var details = await eventReadRepository.GetDetailsByIdAsync(
            query.EventId,
            currentUserContext.UserId,
            dateTimeProvider.UtcNow,
            cancellationToken);

        return details is null
            ? Result<EventDetailsReadModel>.Failure(DomainError.EventNotFound())
            : Result<EventDetailsReadModel>.Success(details);
    }
}
