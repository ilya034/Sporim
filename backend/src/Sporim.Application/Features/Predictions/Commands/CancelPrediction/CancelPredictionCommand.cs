using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Features.Events.Queries;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Application.Features.Predictions.Commands.CancelPrediction;

public sealed record CancelPredictionCommand(PredictionId PredictionId) : ICommand<CancelPredictionResult>;

public sealed record CancelPredictionResult(
    UserPredictionSummaryReadModel Prediction,
    long UpdatedBalance);
