using Sporim.Application.Abstractions.Messaging;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Application.Features.Events.Queries.GetEventDetails;

public sealed record GetEventDetailsQuery(EventId EventId) : IQuery<EventDetailsReadModel>;
