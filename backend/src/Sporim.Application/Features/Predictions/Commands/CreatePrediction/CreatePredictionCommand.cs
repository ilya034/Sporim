using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Features.Events.Queries;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Application.Features.Predictions.Commands.CreatePrediction;

public sealed record CreatePredictionCommand(
    EventId EventId,
    OutcomeId OutcomeId,
    long Stake,
    string? Thesis = null,
    int? EstimatedProbability = null,
    decimal? ExpectedCoefficient = null,
    string? IdempotencyKeyRaw = null) : ICommand<CreatePredictionResult>;

public sealed record CreatePredictionResult(
    UserPredictionSummaryReadModel Prediction,
    long UpdatedBalance,
    bool IsDuplicateReplay);
