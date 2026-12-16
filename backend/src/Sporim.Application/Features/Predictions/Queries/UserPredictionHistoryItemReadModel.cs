using Sporim.Application.Features.Events.Queries;
using Sporim.Domain.Events.Enums;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Application.Features.Predictions.Queries;

public sealed record UserPredictionHistoryItemReadModel(
    UserPredictionSummaryReadModel Prediction,
    EventId EventId,
    string EventTitle,
    string EventSlug,
    EventCategory EventCategory,
    EventStatus EffectiveEventStatus,
    DateTimeOffset EventDateUtc,
    ResolutionReadModel? Resolution);
