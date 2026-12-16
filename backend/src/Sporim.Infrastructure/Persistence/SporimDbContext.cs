using Microsoft.EntityFrameworkCore;
using Sporim.Infrastructure.Persistence.Entities;

namespace Sporim.Infrastructure.Persistence;

public sealed class SporimDbContext(DbContextOptions<SporimDbContext> options) : DbContext(options)
{
    internal AggregateTracker Tracker { get; } = new();

    public DbSet<UserEntity> Users => Set<UserEntity>();
    public DbSet<WalletEntity> Wallets => Set<WalletEntity>();
    public DbSet<LedgerEntryEntity> LedgerEntries => Set<LedgerEntryEntity>();
    public DbSet<EventEntity> Events => Set<EventEntity>();
    public DbSet<EventOutcomeEntity> EventOutcomes => Set<EventOutcomeEntity>();
    public DbSet<FavoriteEventEntity> FavoriteEvents => Set<FavoriteEventEntity>();
    public DbSet<PredictionEntity> Predictions => Set<PredictionEntity>();
    public DbSet<EventResolutionEntity> Resolutions => Set<EventResolutionEntity>();
    public DbSet<PredictionSettlementEntity> PredictionSettlements => Set<PredictionSettlementEntity>();
    public DbSet<AuditLogEntity> AuditLogs => Set<AuditLogEntity>();
    public DbSet<UserStatsEntity> UserStats => Set<UserStatsEntity>();
    public DbSet<ProofMediaMetadataEntity> ProofMediaMetadata => Set<ProofMediaMetadataEntity>();
    public DbSet<OutboxMessageEntity> OutboxMessages => Set<OutboxMessageEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SporimDbContext).Assembly);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        Tracker.SyncChangesToDbContext(this);
        var affectedRows = base.SaveChanges(acceptAllChangesOnSuccess);
        if (acceptAllChangesOnSuccess)
        {
            Tracker.ClearPendingArtifactsAfterSave();
        }

        return affectedRows;
    }

    public override async Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        Tracker.SyncChangesToDbContext(this);
        var affectedRows = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        if (acceptAllChangesOnSuccess)
        {
            Tracker.ClearPendingArtifactsAfterSave();
        }

        return affectedRows;
    }

    internal void ResetTrackingState()
    {
        ChangeTracker.Clear();
        Tracker.Clear();
    }
}
