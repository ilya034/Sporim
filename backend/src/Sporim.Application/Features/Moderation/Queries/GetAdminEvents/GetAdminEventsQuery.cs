using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Features.Events.Queries;

namespace Sporim.Application.Features.Moderation.Queries.GetAdminEvents;

public sealed record GetAdminEventsQuery(string? Status = null) : IQuery<IReadOnlyList<EventDetailsReadModel>>;
