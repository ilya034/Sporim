using Sporim.Domain.Events.Enums;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Application.Features.Proofs.Queries;

public sealed record ProofEventReadModel(
    EventId Id,
    string Slug,
    string Title,
    EventCategory Category,
    EventStatus EffectiveStatus,
    DateTimeOffset EventDateUtc);
