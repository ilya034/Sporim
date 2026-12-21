using Sporim.Application.Abstractions.Messaging;

namespace Sporim.Application.Features.ProfileWallet.Queries.GetMyWallet;

public sealed record GetMyWalletQuery(int Limit = 100) : IQuery<WalletSummaryReadModel>;
