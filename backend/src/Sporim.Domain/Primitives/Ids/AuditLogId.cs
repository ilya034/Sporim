using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Primitives.Ids;

public readonly record struct AuditLogId(Guid Value)
{
    public bool IsEmpty => Value == Guid.Empty;

    public static AuditLogId New()
    {
        return new AuditLogId(Guid.NewGuid());
    }

    public static Result<AuditLogId> Create(Guid value, string fieldName = "auditLogId")
    {
        return value == Guid.Empty
            ? Result<AuditLogId>.Failure(DomainError.Validation(fieldName,
                "Идентификатор записи аудита не может быть пустым."))
            : Result<AuditLogId>.Success(new AuditLogId(value));
    }

    public override string ToString()
    {
        return Value.ToString();
    }
}
