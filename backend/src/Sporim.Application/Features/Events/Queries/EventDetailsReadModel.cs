using Sporim.Domain.Events.Enums;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Application.Features.Events.Queries;

public sealed record EventDetailsReadModel(
    EventId Id,
    string Slug,
    EventCategory Category,
    string Title,
    string Description,
    string ResolutionRules,
    EventStatus EffectiveStatus,
    DateTimeOffset EventDateUtc,
    DateTimeOffset AcceptUntilUtc,
    int ParticipantsCount,
    IReadOnlyList<OutcomeReadModel> Outcomes,
    UserPredictionSummaryReadModel? MyPrediction,
    IReadOnlyList<UserPredictionSummaryReadModel> MyPredictions,
    ResolutionReadModel? Resolution,
    string? ModeratorComment);
