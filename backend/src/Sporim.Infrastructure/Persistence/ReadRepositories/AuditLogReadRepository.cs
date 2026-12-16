using Microsoft.EntityFrameworkCore;
using Sporim.Application.Features.Moderation.Queries;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Infrastructure.Persistence.ReadRepositories;

internal sealed class AuditLogReadRepository(SporimDbContext dbContext) : IAuditLogReadRepository
{
    public async Task<IReadOnlyList<AuditLogReadModel>> ListByTargetAsync(
        string targetType,
        Guid targetId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(targetType) || targetId == Guid.Empty)
        {
            return [];
        }

        var normalizedType = targetType.Trim();

        var logs = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(a => a.TargetType == normalizedType && a.TargetId == targetId)
            .OrderByDescending(a => a.CreatedAtUtc)
            .Select(a => new AuditLogReadModel(
                new AuditLogId(a.Id),
                new UserId(a.ActorId),
                a.Action,
                a.TargetType,
                a.TargetId,
                a.DetailsJson,
                a.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return logs.AsReadOnly();
    }
}
