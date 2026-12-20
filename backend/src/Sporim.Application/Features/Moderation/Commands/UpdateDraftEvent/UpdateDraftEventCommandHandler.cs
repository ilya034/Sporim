using Sporim.Application.Abstractions.Data;
using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Abstractions.Security;
using Sporim.Application.Features.Events.Queries;
using Sporim.Domain.Events.Enums;
using Sporim.Domain.Events.Repositories;
using Sporim.Domain.Events.ValueObjects;
using Sporim.Domain.IdentityWallet;
using Sporim.Domain.IdentityWallet.Repositories;
using Sporim.Domain.Predictions;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;
using Sporim.Domain.Resolution;
using Sporim.Domain.Resolution.Repositories;
using Sporim.Domain.Resolution.Services;

namespace Sporim.Application.Features.Moderation.Commands.UpdateDraftEvent;

public sealed class UpdateDraftEventCommandHandler(
    ICurrentUserContext currentUserContext,
    IUserRepository userRepository,
    IEventRepository eventRepository,
    IEventReadRepository eventReadRepository,
    IPredictionRepository predictionRepository,
    IWalletRepository walletRepository,
    IAuditLogRepository auditLogRepository,
    EventModerationService moderationService,
    EventRefundService refundService,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider)
    : ICommandHandler<UpdateDraftEventCommand, EventDetailsReadModel>
{
    public async Task<Result<EventDetailsReadModel>> HandleAsync(
        UpdateDraftEventCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var actorResult = await ModerationHelper.RequireModeratorAsync(
            currentUserContext,
            userRepository,
            cancellationToken);

        if (actorResult.IsFailure)
        {
            return Result<EventDetailsReadModel>.Failure(actorResult.Error!);
        }

        if (command.EventId.IsEmpty)
        {
            return Result<EventDetailsReadModel>.Failure(DomainError.EventNotFound());
        }

        var actor = actorResult.Value;

        var updateResult = await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var predictionEvent = await eventRepository.GetByIdAsync(command.EventId, ct);
            if (predictionEvent is null)
            {
                return Result.Failure(DomainError.EventNotFound());
            }

            var now = dateTimeProvider.UtcNow;
            var auditLogs = new List<AuditLog>();

            var hasFieldUpdates = command.Title is not null
                || command.Category.HasValue
                || command.Description is not null
                || command.ResolutionRules is not null
                || command.EventDate.HasValue
                || command.AcceptUntil.HasValue
                || command.Outcomes is not null;

            if (hasFieldUpdates)
            {
                var titleResult = command.Title is not null
                    ? EventTitle.Create(command.Title)
                    : Result<EventTitle>.Success(predictionEvent.Title);
                if (titleResult.IsFailure)
                {
                    return Result.Failure(titleResult.Error!);
                }

                var scheduleResult = EventSchedule.Create(
                    command.EventDate ?? predictionEvent.Schedule.EventDateUtc,
                    command.AcceptUntil ?? predictionEvent.Schedule.AcceptUntilUtc);
                if (scheduleResult.IsFailure)
                {
                    return Result.Failure(scheduleResult.Error!);
                }

                IReadOnlyList<OutcomeDraft>? outcomeDrafts = null;
                if (command.Outcomes is not null)
                {
                    var draftsResult = ModerationHelper.BuildOutcomeDrafts(command.Outcomes);
                    if (draftsResult.IsFailure)
                    {
                        return Result.Failure(draftsResult.Error!);
                    }

                    outcomeDrafts = draftsResult.Value;
                }

                var updateAudit = moderationService.UpdateDraft(
                    predictionEvent: predictionEvent,
                    actor: actor,
                    title: titleResult.Value,
                    category: command.Category ?? predictionEvent.Category,
                    description: command.Description ?? predictionEvent.Description,
                    resolutionRules: command.ResolutionRules ?? predictionEvent.ResolutionRules,
                    schedule: scheduleResult.Value,
                    utcNow: now,
                    outcomes: outcomeDrafts);

                if (updateAudit.IsFailure)
                {
                    return Result.Failure(updateAudit.Error!);
                }

                auditLogs.Add(updateAudit.Value);
            }

            if (command.Status.HasValue && command.Status.Value != predictionEvent.Status)
            {
                switch (command.Status.Value)
                {
                    case EventStatus.Open:
                        {
                            var publishAudit = moderationService.PublishEvent(predictionEvent, actor, now);
                            if (publishAudit.IsFailure)
                            {
                                return Result.Failure(publishAudit.Error!);
                            }

                            auditLogs.Add(publishAudit.Value);
                            break;
                        }
                    case EventStatus.Rejected:
                        {
                            var comment = string.IsNullOrWhiteSpace(command.ModeratorComment)
                                ? "Отклонено модератором"
                                : command.ModeratorComment;
                            var rejectAudit = moderationService.RejectUgcProposal(predictionEvent, actor, comment, now);
                            if (rejectAudit.IsFailure)
                            {
                                return Result.Failure(rejectAudit.Error!);
                            }

                            auditLogs.Add(rejectAudit.Value);
                            break;
                        }
                    case EventStatus.Canceled:
                        {
                            var reason = string.IsNullOrWhiteSpace(command.ModeratorComment)
                                ? "Событие отменено модератором"
                                : command.ModeratorComment;
                            var cancelAudit = moderationService.CancelEvent(predictionEvent, actor, reason, now);
                            if (cancelAudit.IsFailure)
                            {
                                return Result.Failure(cancelAudit.Error!);
                            }

                            auditLogs.Add(cancelAudit.Value);

                            var predictions = await predictionRepository.ListByEventAsync(predictionEvent.Id, ct);
                            var walletsByUserId = new Dictionary<UserId, Wallet>();
                            foreach (var userId in predictions.Where(p => !p.IsCanceled && !p.StakeAmount.IsZero).Select(p => p.UserId).Distinct())
                            {
                                var wallet = await walletRepository.GetByUserIdAsync(userId, ct);
                                if (wallet is not null)
                                {
                                    walletsByUserId[userId] = wallet;
                                }
                            }

                            var refundResult = refundService.RefundCanceledEvent(predictionEvent, predictions, walletsByUserId, now);
                            if (refundResult.IsFailure)
                            {
                                return Result.Failure(refundResult.Error!);
                            }

                            break;
                        }
                    default:
                        return Result.Failure(DomainError.InvalidDraftState(
                            $"Переход в статус '{command.Status.Value}' через PATCH не поддерживается."));
                }
            }

            foreach (var log in auditLogs)
            {
                await auditLogRepository.AddAsync(log, ct);
            }

            if (hasFieldUpdates || auditLogs.Count > 0)
            {
                await unitOfWork.SaveChangesAsync(ct);
            }

            return Result.Success();
        }, cancellationToken);

        if (updateResult.IsFailure)
        {
            return Result<EventDetailsReadModel>.Failure(updateResult.Error!);
        }

        var details = await eventReadRepository.GetDetailsByIdAsync(
            command.EventId,
            actor.Id,
            dateTimeProvider.UtcNow,
            cancellationToken);

        return details is null
            ? Result<EventDetailsReadModel>.Failure(DomainError.EventNotFound())
            : Result<EventDetailsReadModel>.Success(details);
    }
}
