using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Features.Events.Queries;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Application.Features.Moderation.Commands.ResolveEvent;

public sealed record ResolveEventCommand(
    EventId EventId,
    OutcomeId WinningOutcomeId,
    string FactSummary,
    string? SourceUrl = null) : ICommand<EventDetailsReadModel>;
