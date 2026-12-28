using Sporim.Api.Common;
using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Features.ProfileWallet.Queries;
using Sporim.Application.Features.ProfileWallet.Queries.GetMyProfile;
using Sporim.Application.Features.ProfileWallet.Queries.GetMyWallet;

namespace Sporim.Api.Endpoints;

public static class ProfileWalletEndpoints
{
    public static IEndpointRouteBuilder MapProfileWalletEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/v1").WithTags("Profile & Wallet");

        api.MapGet("/me", async (
            IQueryHandler<GetMyProfileQuery, UserProfileReadModel> handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetMyProfileQuery(), cancellationToken);
            return result.ToHttpResult(value => value.ToDto());
        })
        .RequireAuthorization()
        .WithSummary("Получить профиль текущего пользователя, баланс и сводную статистику");

        api.MapGet("/wallet", async (
            IQueryHandler<GetMyWalletQuery, WalletSummaryReadModel> handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetMyWalletQuery(), cancellationToken);
            return result.ToHttpResult(value => value.ToDto());
        })
        .RequireAuthorization()
        .WithSummary("Получить баланс игровых баллов и историю операций (Ledger)");

        return app;
    }
}
