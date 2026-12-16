using FluentValidation;
using Sporim.Application.Abstractions.Data;
using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Abstractions.Security;
using Sporim.Application.Common.Validation;
using Sporim.Application.Features.Events.Queries;
using Sporim.Domain.Events.Repositories;
using Sporim.Domain.IdentityWallet;
using Sporim.Domain.IdentityWallet.Repositories;
using Sporim.Domain.Predictions;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;
using Sporim.Domain.Resolution.Policies;
using Sporim.Domain.Resolution.Repositories;
using Sporim.Domain.Resolution.Services;
using Sporim.Domain.Resolution.ValueObjects;

namespace Sporim.Application.Features.Moderation.Commands.ResolveEvent;

public sealed class ResolveEventCommandHandler(
    IValidator<ResolveEventCommand> validator,
    ICurrentUserContext currentUserContext,
    IUserRepository userRepository,
    IEventRepository eventRepository,
    IEventReadRepository eventReadRepository,
    IPredictionRepository predictionRepository,
    IWalletRepository walletRepository,
    IEventResolutionRepository resolutionRepository,
    IPredictionSettlementRepository settlementRepository,
    IAuditLogRepository auditLogRepository,
    EventResolutionService resolutionService,
    EventSettlementService settlementService,
    IPayoutPolicy payoutPolicy,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider)
    : ICommandHandler<ResolveEventCommand, EventDetailsReadModel>
{
    public async Task<Result<EventDetailsReadModel>> HandleAsync(
        ResolveEventCommand command,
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

        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToFailureResult<EventDetailsReadModel>();
        }

        var factSummaryResult = FactSummary.Create(command.FactSummary);
        if (factSummaryResult.IsFailure)
        {
            return Result<EventDetailsReadModel>.Failure(factSummaryResult.Error!);
        }

        var sourceUrlResult = ProofSourceUrl.CreateOptional(command.SourceUrl);
        if (sourceUrlResult.IsFailure)
        {
            return Result<EventDetailsReadModel>.Failure(sourceUrlResult.Error!);
        }

        var sourceUrl = sourceUrlResult.Value;

        var actor = actorResult.Value;

        var resolveResult = await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var predictionEvent = await eventRepository.GetByIdAsync(command.EventId, ct);
            if (predictionEvent is null)
            {
                return Result.Failure(DomainError.EventNotFound());
            }

            var now = dateTimeProvider.UtcNow;

            var outcomeResult = resolutionService.ResolveEvent(
                predictionEvent: predictionEvent,
                actor: actor,
                winningOutcomeId: command.WinningOutcomeId,
                factSummary: factSummaryResult.Value,
                sourceUrl: sourceUrl,
                utcNow: now);

            if (outcomeResult.IsFailure)
            {
                return Result.Failure(outcomeResult.Error!);
            }

            var (resolution, auditLog) = outcomeResult.Value;

            var predictions = await predictionRepository.ListByEventAsync(predictionEvent.Id, ct);
            var alreadySettledIds = await settlementRepository.GetSettledPredictionIdsByEventAsync(predictionEvent.Id, ct);

            var settlementsResult = settlementService.SettleEvent(
                resolution: resolution,
                eventPredictions: predictions,
                payoutPolicy: payoutPolicy,
                utcNow: now,
                alreadySettledPredictionIds: alreadySettledIds);

            if (settlementsResult.IsFailure)
            {
                return Result.Failure(settlementsResult.Error!);
            }

            var settlements = settlementsResult.Value;
            var walletsCache = new Dictionary<UserId, Wallet>();

            foreach (var settlement in settlements)
            {
                if (settlement.PayoutAmount.IsZero)
                {
                    continue;
                }

                if (!walletsCache.TryGetValue(settlement.UserId, out var wallet))
                {
                    wallet = await walletRepository.GetByUserIdAsync(settlement.UserId, ct);
                    if (wallet is null)
                    {
                        return Result.Failure(DomainError.Internal(
                            $"Не найден кошелёк пользователя {settlement.UserId} для начисления выплаты."));
                    }

                    walletsCache[settlement.UserId] = wallet;
                }

                var applyResult = settlementService.ApplySettlementToWallet(
                    settlement,
                    wallet,
                    predictionEvent.Title.Value,
                    now);

                if (applyResult.IsFailure)
                {
                    return Result.Failure(applyResult.Error!);
                }
            }

            await resolutionRepository.AddAsync(resolution, ct);
            if (settlements.Count > 0)
            {
                await settlementRepository.AddRangeAsync(settlements, ct);
            }

            await auditLogRepository.AddAsync(auditLog, ct);
            await unitOfWork.SaveChangesAsync(ct);

            return Result.Success();
        }, cancellationToken);

        if (resolveResult.IsFailure)
        {
            return Result<EventDetailsReadModel>.Failure(resolveResult.Error!);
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
