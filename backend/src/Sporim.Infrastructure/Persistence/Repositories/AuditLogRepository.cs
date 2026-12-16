using Sporim.Domain.Resolution;
using Sporim.Domain.Resolution.Repositories;
using Sporim.Infrastructure.Persistence.Mappers;

namespace Sporim.Infrastructure.Persistence.Repositories;

internal sealed class AuditLogRepository(SporimDbContext dbContext) : IAuditLogRepository
{
    public async Task AddAsync(AuditLog auditLog, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(auditLog);

        var entity = AuditLogMapper.ToEntity(auditLog);
        await dbContext.AuditLogs.AddAsync(entity, cancellationToken);
    }
}
