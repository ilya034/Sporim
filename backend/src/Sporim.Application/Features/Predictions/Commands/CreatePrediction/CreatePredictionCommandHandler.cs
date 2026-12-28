using FluentValidation;
using Sporim.Application.Abstractions.Data;
using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Abstractions.Security;
using Sporim.Application.Common.Validation;
using Sporim.Application.Features.Events.Queries;
using Sporim.Domain.Analytics;
using Sporim.Domain.Events;
using Sporim.Domain.Events.Repositories;
using Sporim.Domain.IdentityWallet.Repositories;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Predictions;
using Sporim.Domain.Predictions.ValueObjects;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Application.Features.Predictions.Commands.CreatePrediction;

public sealed class CreatePredictionCommandHandler(
    IValidator<CreatePredictionCommand> validator,
    ICurrentUserContext currentUserContext,
    IEventRepository eventRepository,
    IPredictionRepository predictionRepository,
    IWalletRepository walletRepository,
    IUserStatsRepository userStatsRepository,
    PredictionPlacementService placementService,
    IShortCodeGenerator shortCodeGenerator,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider)
    : ICommandHandler<CreatePredictionCommand, CreatePredictionResult>
{
    private const int MaxShortCodeAttempts = 5;

    public async Task<Result<CreatePredictionResult>> HandleAsync(
        CreatePredictionCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!currentUserContext.IsAuthenticated || !currentUserContext.UserId.HasValue)
        {
            return Result<CreatePredictionResult>.Failure(
                DomainError.Unauthorized("Войдите, чтобы сделать прогноз."));
        }

        if (command.EventId.IsEmpty)
        {
            return Result<CreatePredictionResult>.Failure(DomainError.EventNotFound());
        }

        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToFailureResult<CreatePredictionResult>();
        }

        var idempotencyKeyResult = IdempotencyKey.Create(Guid.Parse(command.IdempotencyKeyRaw!));
        if (idempotencyKeyResult.IsFailure)
        {
            return Result<CreatePredictionResult>.Failure(idempotencyKeyResult.Error!);
        }

        var stakeResult = Points.Create(command.Stake);
        if (stakeResult.IsFailure)
        {
            return Result<CreatePredictionResult>.Failure(stakeResult.Error!);
        }

        var thesisResult = ThesisText.CreateOptional(command.Thesis);
        if (thesisResult.IsFailure)
        {
            return Result<CreatePredictionResult>.Failure(thesisResult.Error!);
        }

        EstimatedProbability? estimatedProbability = null;
        if (command.EstimatedProbability.HasValue)
        {
            var probabilityResult = EstimatedProbability.Create(command.EstimatedProbability.Value);
            if (probabilityResult.IsFailure)
            {
                return Result<CreatePredictionResult>.Failure(probabilityResult.Error!);
            }

            estimatedProbability = probabilityResult.Value;
        }

        var userId = currentUserContext.UserId.Value;

        return await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var predictionEvent = await eventRepository.GetByIdAsync(command.EventId, ct);
            if (predictionEvent is null)
            {
                return Result<CreatePredictionResult>.Failure(DomainError.EventNotFound());
            }

            var wallet = await walletRepository.GetByUserIdAsync(userId, ct);
            if (wallet is null)
            {
                return Result<CreatePredictionResult>.Failure(
                    DomainError.Unauthorized("Кошелёк пользователя не найден."));
            }

            var existingByKey = await predictionRepository.GetByIdempotencyKeyAsync(idempotencyKeyResult.Value, ct);
            var now = dateTimeProvider.UtcNow;

            ShortCode shortCode;
            decimal currentCoefficient;

            if (existingByKey is not null)
            {
                shortCode = existingByKey.ShortCode;
                currentCoefficient = existingByKey.Coefficient;
            }
            else
            {
                var shortCodeResult = await GenerateUniqueShortCodeAsync(ct);
                if (shortCodeResult.IsFailure)
                {
                    return Result<CreatePredictionResult>.Failure(shortCodeResult.Error!);
                }

                shortCode = shortCodeResult.Value;

                var eventPredictions = await predictionRepository.ListByEventAsync(predictionEvent.Id, ct);
                currentCoefficient = CalculateOutcomeCoefficient(predictionEvent, eventPredictions, command.OutcomeId);
            }

            var placementResult = placementService.PlaceOrReplayPrediction(
                predictionEvent: predictionEvent,
                wallet: wallet,
                outcomeId: command.OutcomeId,
                stake: stakeResult.Value,
                estimatedProbability: estimatedProbability,
                thesis: thesisResult.Value,
                idempotencyKey: idempotencyKeyResult.Value,
                shortCode: shortCode,
                utcNow: now,
                existingByIdempotencyKey: existingByKey,
                coefficient: currentCoefficient,
                expectedCoefficient: command.ExpectedCoefficient);

            if (placementResult.IsFailure)
            {
                return Result<CreatePredictionResult>.Failure(placementResult.Error!);
            }

            var outcome = placementResult.Value;

            if (!outcome.IsDuplicateReplay)
            {
                await predictionRepository.AddAsync(outcome.Prediction, ct);

                var stats = await userStatsRepository.GetByUserIdAsync(userId, ct);
                if (stats is null)
                {
                    var initialStatsResult = UserStats.CreateInitial(userId, now);
                    if (initialStatsResult.IsFailure)
                    {
                        return Result<CreatePredictionResult>.Failure(initialStatsResult.Error!);
                    }

                    stats = initialStatsResult.Value;
                    await userStatsRepository.AddAsync(stats, ct);
                }

                var recordResult = stats.RecordPredictionPlaced(outcome.Prediction.Id, now);
                if (recordResult.IsFailure)
                {
                    return Result<CreatePredictionResult>.Failure(recordResult.Error!);
                }

                await unitOfWork.SaveChangesAsync(ct);
            }

            var summary = BuildSummary(outcome.Prediction, predictionEvent);
            return Result<CreatePredictionResult>.Success(new CreatePredictionResult(
                summary,
                outcome.UpdatedBalance.Value,
                outcome.IsDuplicateReplay));
        }, cancellationToken);
    }

    private async Task<Result<ShortCode>> GenerateUniqueShortCodeAsync(CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < MaxShortCodeAttempts; attempt++)
        {
            var candidate = shortCodeGenerator.Generate();
            var existing = await predictionRepository.GetByShortCodeAsync(candidate, cancellationToken);
            if (existing is null)
            {
                return Result<ShortCode>.Success(candidate);
            }
        }

        return Result<ShortCode>.Failure(
            DomainError.Internal("Не удалось сгенерировать уникальный короткий код прогноза."));
    }

    private static decimal CalculateOutcomeCoefficient(
        PredictionEvent predictionEvent,
        IReadOnlyList<Prediction> eventPredictions,
        OutcomeId outcomeId)
    {
        var latestActiveByUser = eventPredictions
            .Where(p => !p.IsCanceled)
            .GroupBy(p => p.UserId)
            .Select(g => g
                .OrderByDescending(p => p.CreatedAtUtc)
                .ThenByDescending(p => p.Id.Value)
                .First())
            .ToList();

        double? consensusPercent = null;
        if (latestActiveByUser.Count > 0)
        {
            var outcomeVotes = latestActiveByUser.Count(p => p.OutcomeId == outcomeId);
            consensusPercent = Math.Round(
                outcomeVotes * 100.0 / latestActiveByUser.Count,
                1,
                MidpointRounding.AwayFromZero);
        }

        return PredictionPricing.CalculateOutcomeCoefficient(
            consensusPercent,
            Math.Max(1, predictionEvent.Outcomes.Count));
    }

    private static UserPredictionSummaryReadModel BuildSummary(Prediction prediction, PredictionEvent predictionEvent)
    {
        var outcomeTitle = predictionEvent.Outcomes
            .FirstOrDefault(o => o.Id == prediction.OutcomeId)?.Title ?? string.Empty;

        CancellationQuoteReadModel? cancellationQuote = null;
        if (!prediction.StakeAmount.IsZero)
        {
            var quote = PredictionPricing.QuoteCancellation(prediction.StakeAmount, prediction.Coefficient);
            cancellationQuote = new CancellationQuoteReadModel(
                quote.Coefficient,
                quote.DeductionPercent,
                quote.RefundAmount.Value);
        }

        return new UserPredictionSummaryReadModel(
            Id: prediction.Id,
            ShortCode: prediction.ShortCode.Value,
            ProofUrl: $"/p/{prediction.ShortCode.Value}",
            OutcomeId: prediction.OutcomeId,
            OutcomeTitle: outcomeTitle,
            StakeAmount: prediction.StakeAmount.Value,
            EstimatedProbability: prediction.EstimatedProbability?.Value,
            ThesisText: prediction.Thesis?.Value,
            CreatedAtUtc: prediction.CreatedAtUtc,
            IsWin: null,
            PayoutAmount: null,
            CanceledAtUtc: prediction.CanceledAtUtc,
            CancellationQuote: cancellationQuote,
            Coefficient: prediction.Coefficient);
    }
}
