using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Abstractions.Security;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Application.Features.ProfileWallet.Queries.GetMyWallet;

public sealed class GetMyWalletQueryHandler(
    ICurrentUserContext currentUserContext,
    IWalletReadRepository walletReadRepository)
    : IQueryHandler<GetMyWalletQuery, WalletSummaryReadModel>
{
    public async Task<Result<WalletSummaryReadModel>> HandleAsync(
        GetMyWalletQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (!currentUserContext.IsAuthenticated || !currentUserContext.UserId.HasValue)
        {
            return Result<WalletSummaryReadModel>.Failure(
                DomainError.Unauthorized("Требуется авторизация для доступа к кошельку."));
        }

        var summary = await walletReadRepository.GetSummaryByUserIdAsync(
            currentUserContext.UserId.Value,
            query.Limit,
            cancellationToken);

        return summary is null
            ? Result<WalletSummaryReadModel>.Failure(DomainError.Unauthorized("Кошелёк пользователя не найден."))
            : Result<WalletSummaryReadModel>.Success(summary);
    }
}
