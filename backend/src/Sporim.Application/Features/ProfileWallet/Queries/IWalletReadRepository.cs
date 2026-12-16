using Sporim.Domain.Primitives.Ids;

namespace Sporim.Application.Features.ProfileWallet.Queries;

public interface IWalletReadRepository
{
    Task<WalletSummaryReadModel?> GetSummaryByUserIdAsync(
        UserId userId,
        int limit = 100,
        CancellationToken cancellationToken = default);
}
