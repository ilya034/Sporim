using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Features.Events.Queries;
using Sporim.Domain.Events.Enums;

namespace Sporim.Application.Features.Moderation.Commands.CreateDraftEvent;

public sealed record CreateDraftEventCommand(
    string Title,
    string? Slug,
    EventCategory Category,
    string Description,
    string ResolutionRules,
    DateTimeOffset EventDate,
    DateTimeOffset AcceptUntil,
    IReadOnlyList<DraftOutcomeInputModel> Outcomes) : ICommand<EventDetailsReadModel>;
