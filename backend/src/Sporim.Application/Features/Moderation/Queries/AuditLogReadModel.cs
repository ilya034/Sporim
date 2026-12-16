using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Resolution;

namespace Sporim.Application.Features.Moderation.Queries;

public sealed record AuditLogReadModel(
    AuditLogId Id,
    UserId ActorId,
    AuditAction Action,
    string TargetType,
    Guid TargetId,
    string DetailsJson,
    DateTimeOffset CreatedAtUtc);
