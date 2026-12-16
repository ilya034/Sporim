using Sporim.Domain.Resolution;

namespace Sporim.Infrastructure.Persistence.Entities;

public sealed class AuditLogEntity
{
    public Guid Id { get; set; }
    public Guid ActorId { get; set; }
    public AuditAction Action { get; set; }
    public string TargetType { get; set; } = string.Empty;
    public Guid TargetId { get; set; }
    public string DetailsJson { get; set; } = "{}";
    public DateTimeOffset CreatedAtUtc { get; set; }

    public UserEntity? Actor { get; set; }
}
