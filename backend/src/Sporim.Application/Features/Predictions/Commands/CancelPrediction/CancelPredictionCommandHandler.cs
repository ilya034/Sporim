using Sporim.Application.Abstractions.Data;
using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Abstractions.Security;
using Sporim.Application.Features.Events.Queries;
using Sporim.Domain.Events.Repositories;
using Sporim.Domain.IdentityWallet.Repositories;
using Sporim.Domain.Predictions;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Results;
using Sporim.Domain.Resolution.Repositories;

namespace Sporim.Application.Features.Predictions.Commands.CancelPrediction;

public sealed class CancelPredictionCommandHandler(
    ICurrentUserContext currentUserContext,
    IPredictionRepository predictionRepository,
    IEventRepository eventRepository,
    IWalletRepository walletRepository,
    IPredictionSettlementRepository settlementRepository,
    PredictionCancellationService cancellationService,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider)
    : ICommandHandler<CancelPredictionCommand, CancelPredictionResult>
{
    public async Task<Result<CancelPredictionResult>> HandleAsync(
        CancelPredictionCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!currentUserContext.IsAuthenticated || !currentUserContext.UserId.HasValue)
        {
            return Result<CancelPredictionResult>.Failure(
                DomainError.Unauthorized("Войдите, чтобы отменить ставку."));
        }

        if (command.PredictionId.IsEmpty)
        {
            return Result<CancelPredictionResult>.Failure(DomainError.PredictionNotFound());
        }

        var userId = currentUserContext.UserId.Value;

        return await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var prediction = await predictionRepository.GetByIdAsync(command.PredictionId, ct);
            if (prediction is null || prediction.UserId != userId)
            {
                return Result<CancelPredictionResult>.Failure(DomainError.PredictionNotFound());
            }

            var predictionEvent = await eventRepository.GetByIdAsync(prediction.EventId, ct);
            if (predictionEvent is null)
            {
                return Result<CancelPredictionResult>.Failure(DomainError.EventNotFound());
            }

            var wallet = await walletRepository.GetByUserIdAsync(userId, ct);
            if (wallet is null)
            {
                return Result<CancelPredictionResult>.Failure(
                    DomainError.Internal("Не найден кошелёк пользователя."));
            }

            var settledIds = await settlementRepository.GetSettledPredictionIdsByEventAsync(predictionEvent.Id, ct);
            var isSettled = settledIds.Contains(prediction.Id);

            var cancelResult = cancellationService.CancelPrediction(
                prediction: prediction,
                predictionEvent: predictionEvent,
                wallet: wallet,
                isSettled: isSettled,
                utcNow: dateTimeProvider.UtcNow);

            if (cancelResult.IsFailure)
            {
                return Result<CancelPredictionResult>.Failure(cancelResult.Error!);
            }

            var outcome = cancelResult.Value;

            if (!outcome.WasAlreadyCanceled)
            {
                await unitOfWork.SaveChangesAsync(ct);
            }

            var outcomeTitle = predictionEvent.Outcomes
                .FirstOrDefault(o => o.Id == prediction.OutcomeId)?.Title ?? string.Empty;

            var summary = new UserPredictionSummaryReadModel(
                Id: outcome.Prediction.Id,
                ShortCode: outcome.Prediction.ShortCode.Value,
                ProofUrl: $"/p/{outcome.Prediction.ShortCode.Value}",
                OutcomeId: outcome.Prediction.OutcomeId,
                OutcomeTitle: outcomeTitle,
                StakeAmount: outcome.Prediction.StakeAmount.Value,
                EstimatedProbability: outcome.Prediction.EstimatedProbability?.Value,
                ThesisText: outcome.Prediction.Thesis?.Value,
                CreatedAtUtc: outcome.Prediction.CreatedAtUtc,
                IsWin: null,
                PayoutAmount: null,
                CanceledAtUtc: outcome.Prediction.CanceledAtUtc,
                CancellationQuote: new CancellationQuoteReadModel(
                    outcome.Quote.Coefficient,
                    outcome.Quote.DeductionPercent,
                    outcome.Quote.RefundAmount.Value),
                Coefficient: outcome.Prediction.Coefficient);

            return Result<CancelPredictionResult>.Success(new CancelPredictionResult(
                summary,
                outcome.UpdatedBalance.Value));
        }, cancellationToken);
    }
}
