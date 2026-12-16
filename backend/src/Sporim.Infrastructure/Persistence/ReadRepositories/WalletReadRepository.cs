using Microsoft.EntityFrameworkCore;
using Sporim.Application.Features.ProfileWallet.Queries;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Infrastructure.Persistence.ReadRepositories;

internal sealed class WalletReadRepository(SporimDbContext dbContext) : IWalletReadRepository
{
    private const int DefaultLimit = 100;
    private const int MaxLimit = 500;

    public async Task<WalletSummaryReadModel?> GetSummaryByUserIdAsync(
        UserId userId,
        int limit = DefaultLimit,
        CancellationToken cancellationToken = default)
    {
        var normalizedLimit = limit < 1 ? DefaultLimit : Math.Min(limit, MaxLimit);

        var wallet = await dbContext.Wallets
            .AsNoTracking()
            .Where(w => w.UserId == userId.Value)
            .Select(w => new { w.Balance, w.UpdatedAtUtc })
            .FirstOrDefaultAsync(cancellationToken);

        if (wallet is null)
        {
            return null;
        }

        var transactions = await dbContext.LedgerEntries
            .AsNoTracking()
            .Where(l => l.UserId == userId.Value)
            .OrderByDescending(l => l.CreatedAtUtc)
            .Take(normalizedLimit)
            .Select(l => new LedgerTransactionReadModel(
                new LedgerEntryId(l.Id),
                l.AmountDelta,
                l.Reason,
                l.ReferenceType,
                l.ReferenceId,
                l.Description,
                l.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new WalletSummaryReadModel(wallet.Balance, wallet.UpdatedAtUtc, transactions.AsReadOnly());
    }
}
