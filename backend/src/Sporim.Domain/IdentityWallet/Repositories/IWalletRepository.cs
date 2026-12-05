using Sporim.Domain.Primitives.Ids;

namespace Sporim.Domain.IdentityWallet.Repositories;

public interface IWalletRepository
{
    Task<Wallet?> GetByUserIdAsync(UserId userId, CancellationToken cancellationToken = default);
    Task AddAsync(Wallet wallet, CancellationToken cancellationToken = default);
}
