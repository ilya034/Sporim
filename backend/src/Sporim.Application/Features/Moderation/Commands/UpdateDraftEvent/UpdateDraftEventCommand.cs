using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Features.Events.Queries;
using Sporim.Domain.Events.Enums;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Application.Features.Moderation.Commands.UpdateDraftEvent;

public sealed record UpdateDraftEventCommand(
    EventId EventId,
    string? Title = null,
    EventCategory? Category = null,
    string? Description = null,
    string? ResolutionRules = null,
    DateTimeOffset? EventDate = null,
    DateTimeOffset? AcceptUntil = null,
    EventStatus? Status = null,
    IReadOnlyList<DraftOutcomeInputModel>? Outcomes = null,
    string? ModeratorComment = null) : ICommand<EventDetailsReadModel>;
