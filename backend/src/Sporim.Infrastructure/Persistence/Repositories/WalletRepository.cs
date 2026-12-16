using Microsoft.EntityFrameworkCore;
using Sporim.Domain.IdentityWallet;
using Sporim.Domain.IdentityWallet.Enums;
using Sporim.Domain.IdentityWallet.Repositories;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Primitives.Ids;
using Sporim.Infrastructure.Persistence.Mappers;

namespace Sporim.Infrastructure.Persistence.Repositories;

internal sealed class WalletRepository(SporimDbContext dbContext) : IWalletRepository
{
    public async Task<Wallet?> GetByUserIdAsync(UserId userId, CancellationToken cancellationToken = default)
    {
        if (dbContext.Tracker.Wallets.TryGet(userId, out var cached))
        {
            return cached;
        }

        var entity = await dbContext.Wallets
            .FirstOrDefaultAsync(w => w.UserId == userId.Value, cancellationToken);

        if (entity is null)
        {
            return null;
        }

        var ledgerOperations = await dbContext.LedgerEntries
            .AsNoTracking()
            .Where(l => l.UserId == userId.Value)
            .Select(l => new LedgerOperationRecord(l.Reason, l.ReferenceType, l.ReferenceId, l.AmountDelta))
            .ToListAsync(cancellationToken);

        var wallet = WalletMapper.ToDomain(entity, ledgerOperations);
        return dbContext.Tracker.TrackWallet(wallet, entity);
    }

    public Task<bool> HasLedgerEntryAsync(
        UserId userId,
        LedgerReason reason,
        LedgerReference reference,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(reference);

        if (dbContext.Tracker.Wallets.TryGet(userId, out var cached))
        {
            return Task.FromResult(cached.HasAppliedOperation(reason, reference));
        }

        return dbContext.LedgerEntries
            .AsNoTracking()
            .AnyAsync(
                l => l.UserId == userId.Value &&
                     l.Reason == reason &&
                     l.ReferenceType == reference.Type &&
                     l.ReferenceId == reference.ReferenceId,
                cancellationToken);
    }

    public async Task AddAsync(Wallet wallet, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(wallet);

        var entity = WalletMapper.ToEntity(wallet);
        await dbContext.Wallets.AddAsync(entity, cancellationToken);
        dbContext.Tracker.TrackWallet(wallet, entity);
    }
}
