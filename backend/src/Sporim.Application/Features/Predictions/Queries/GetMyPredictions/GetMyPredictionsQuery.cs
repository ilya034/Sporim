using Sporim.Application.Abstractions.Messaging;

namespace Sporim.Application.Features.Predictions.Queries.GetMyPredictions;

public sealed record GetMyPredictionsQuery(
    string? Status = null,
    string? Category = null) : IQuery<IReadOnlyList<UserPredictionHistoryItemReadModel>>;
