using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Resolution;

public sealed class AuditLog : Entity<AuditLogId>
{
    private AuditLog(
        AuditLogId id,
        UserId actorId,
        AuditAction action,
        string targetType,
        Guid targetId,
        string detailsJson,
        DateTimeOffset createdAtUtc)
        : base(id)
    {
        ActorId = actorId;
        Action = action;
        TargetType = targetType;
        TargetId = targetId;
        DetailsJson = detailsJson;
        CreatedAtUtc = createdAtUtc.ToUniversalTime();
    }

    public UserId ActorId { get; }
    public AuditAction Action { get; }
    public string TargetType { get; }
    public Guid TargetId { get; }
    public string DetailsJson { get; }
    public DateTimeOffset CreatedAtUtc { get; }

    public static Result<AuditLog> Create(
        UserId actorId,
        AuditAction action,
        string targetType,
        Guid targetId,
        string detailsJson,
        DateTimeOffset utcNow,
        AuditLogId? id = null)
    {
        if (actorId.IsEmpty)
        {
            return Result<AuditLog>.Failure(DomainError.Validation("actorId",
                "Идентификатор актора аудита не может быть пустым."));
        }

        if (!Enum.IsDefined(action))
        {
            return Result<AuditLog>.Failure(DomainError.Validation("action", "Указано неизвестное действие аудита."));
        }

        if (string.IsNullOrWhiteSpace(targetType))
        {
            return Result<AuditLog>.Failure(DomainError.Validation("targetType",
                "Тип целевого объекта аудита обязателен."));
        }

        if (targetId == Guid.Empty)
        {
            return Result<AuditLog>.Failure(DomainError.Validation("targetId",
                "Идентификатор целевого объекта аудита не может быть пустым."));
        }

        if (id.HasValue && id.Value.IsEmpty)
        {
            return Result<AuditLog>.Failure(DomainError.Validation("auditLogId",
                "Идентификатор записи аудита не может быть пустым."));
        }

        var normalizedJson = string.IsNullOrWhiteSpace(detailsJson) ? "{}" : detailsJson.Trim();

        return Result<AuditLog>.Success(new AuditLog(
            id ?? AuditLogId.New(),
            actorId,
            action,
            targetType.Trim(),
            targetId,
            normalizedJson,
            utcNow));
    }
}
