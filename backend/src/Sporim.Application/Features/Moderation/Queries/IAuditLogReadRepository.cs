namespace Sporim.Application.Features.Moderation.Queries;

public interface IAuditLogReadRepository
{
    Task<IReadOnlyList<AuditLogReadModel>> ListByTargetAsync(
        string targetType,
        Guid targetId,
        CancellationToken cancellationToken = default);
}
