using Sporim.Application.Abstractions.Messaging;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Application.Features.Moderation.Commands.DeleteDraftEvent;

public sealed record DeleteDraftEventCommand(EventId EventId) : ICommand;
