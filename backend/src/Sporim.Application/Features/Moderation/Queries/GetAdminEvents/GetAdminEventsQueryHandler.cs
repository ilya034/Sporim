using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Abstractions.Security;
using Sporim.Application.Features.Events;
using Sporim.Application.Features.Events.Queries;
using Sporim.Domain.Events.Enums;
using Sporim.Domain.IdentityWallet.Repositories;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Application.Features.Moderation.Queries.GetAdminEvents;

public sealed class GetAdminEventsQueryHandler(
    ICurrentUserContext currentUserContext,
    IUserRepository userRepository,
    IEventReadRepository eventReadRepository,
    IDateTimeProvider dateTimeProvider)
    : IQueryHandler<GetAdminEventsQuery, IReadOnlyList<EventDetailsReadModel>>
{
    public async Task<Result<IReadOnlyList<EventDetailsReadModel>>> HandleAsync(
        GetAdminEventsQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var actorResult = await ModerationHelper.RequireModeratorAsync(
            currentUserContext,
            userRepository,
            cancellationToken);

        if (actorResult.IsFailure)
        {
            return Result<IReadOnlyList<EventDetailsReadModel>>.Failure(actorResult.Error!);
        }

        EventStatus? status = null;
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            if (!EventEnumParser.TryParseStatus(query.Status, out var parsedStatus))
            {
                return Result<IReadOnlyList<EventDetailsReadModel>>.Failure(DomainError.Validation(
                    "status",
                    "Указан неизвестный статус события."));
            }

            status = parsedStatus;
        }

        var items = await eventReadRepository.ListForModerationAsync(
            status,
            dateTimeProvider.UtcNow,
            cancellationToken);

        return Result<IReadOnlyList<EventDetailsReadModel>>.Success(items);
    }
}
