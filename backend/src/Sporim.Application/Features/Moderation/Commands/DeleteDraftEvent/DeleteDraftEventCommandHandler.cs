using Sporim.Application.Abstractions.Data;
using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Abstractions.Security;
using Sporim.Domain.Events.Repositories;
using Sporim.Domain.IdentityWallet.Repositories;
using Sporim.Domain.Predictions;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Results;
using Sporim.Domain.Resolution.Repositories;
using Sporim.Domain.Resolution.Services;

namespace Sporim.Application.Features.Moderation.Commands.DeleteDraftEvent;

public sealed class DeleteDraftEventCommandHandler(
    ICurrentUserContext currentUserContext,
    IUserRepository userRepository,
    IEventRepository eventRepository,
    IPredictionRepository predictionRepository,
    IAuditLogRepository auditLogRepository,
    EventModerationService moderationService,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider)
    : ICommandHandler<DeleteDraftEventCommand>
{
    public async Task<Result> HandleAsync(
        DeleteDraftEventCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var actorResult = await ModerationHelper.RequireModeratorAsync(
            currentUserContext,
            userRepository,
            cancellationToken);

        if (actorResult.IsFailure)
        {
            return Result.Failure(actorResult.Error!);
        }

        if (command.EventId.IsEmpty)
        {
            return Result.Failure(DomainError.EventNotFound());
        }

        return await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var predictionEvent = await eventRepository.GetByIdAsync(command.EventId, ct);
            if (predictionEvent is null)
            {
                return Result.Failure(DomainError.EventNotFound());
            }

            var hasPredictions = await predictionRepository.ExistsForEventAsync(predictionEvent.Id, ct);
            var deleteAudit = moderationService.PrepareDeleteDraft(
                predictionEvent,
                actorResult.Value,
                hasPredictions,
                dateTimeProvider.UtcNow);

            if (deleteAudit.IsFailure)
            {
                return Result.Failure(deleteAudit.Error!);
            }

            eventRepository.Remove(predictionEvent);
            await auditLogRepository.AddAsync(deleteAudit.Value, ct);
            await unitOfWork.SaveChangesAsync(ct);

            return Result.Success();
        }, cancellationToken);
    }
}
