using Sporim.Domain.Events.Enums;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Application.Features.Events.Queries;

public sealed record EventCardReadModel(
    EventId Id,
    string Slug,
    EventCategory Category,
    string Title,
    string DescriptionSnippet,
    EventStatus EffectiveStatus,
    DateTimeOffset EventDateUtc,
    DateTimeOffset AcceptUntilUtc,
    int ParticipantsCount,
    IReadOnlyList<OutcomeReadModel> Outcomes,
    UserPredictionSummaryReadModel? MyPrediction);
