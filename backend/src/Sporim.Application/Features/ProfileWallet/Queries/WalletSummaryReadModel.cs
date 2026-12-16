namespace Sporim.Application.Features.ProfileWallet.Queries;

public sealed record WalletSummaryReadModel(
    long Balance,
    DateTimeOffset UpdatedAtUtc,
    IReadOnlyList<LedgerTransactionReadModel> Transactions);
