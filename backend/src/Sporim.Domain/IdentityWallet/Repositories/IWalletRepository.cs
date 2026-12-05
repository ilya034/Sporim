using Sporim.Domain.IdentityWallet.Enums;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Domain.IdentityWallet.Repositories;

public interface IWalletRepository
{
    Task<Wallet?> GetByUserIdAsync(UserId userId, CancellationToken cancellationToken = default);

    Task<bool> HasLedgerEntryAsync(
        UserId userId,
        LedgerReason reason,
        LedgerReference reference,
        CancellationToken cancellationToken = default);

    Task AddAsync(Wallet wallet, CancellationToken cancellationToken = default);
}
