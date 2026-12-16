using Sporim.Domain.Resolution;
using Sporim.Infrastructure.Persistence.Entities;

namespace Sporim.Infrastructure.Persistence.Mappers;

internal static class AuditLogMapper
{
    public static AuditLogEntity ToEntity(AuditLog auditLog)
    {
        return new AuditLogEntity
        {
            Id = auditLog.Id.Value,
            ActorId = auditLog.ActorId.Value,
            Action = auditLog.Action,
            TargetType = auditLog.TargetType,
            TargetId = auditLog.TargetId,
            DetailsJson = auditLog.DetailsJson,
            CreatedAtUtc = auditLog.CreatedAtUtc
        };
    }
}
