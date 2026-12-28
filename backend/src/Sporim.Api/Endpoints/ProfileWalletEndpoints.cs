using Microsoft.AspNetCore.Mvc;
using Sporim.Api.Common;
using Sporim.Api.Contracts;
using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Features.ProfileWallet.Commands.UpdateMyProfile;
using Sporim.Application.Features.ProfileWallet.Queries;
using Sporim.Application.Features.ProfileWallet.Queries.GetLeaderboard;
using Sporim.Application.Features.ProfileWallet.Queries.GetMyProfile;
using Sporim.Application.Features.ProfileWallet.Queries.GetMyWallet;
using Sporim.Application.Features.ProfileWallet.Queries.GetPublicUserProfile;
using Sporim.Domain.Primitives.Results;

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

        api.MapPatch("/me", async (
            [FromBody] UpdateMyProfileRequest? request,
            ICommandHandler<UpdateMyProfileCommand, UserProfileReadModel> handler,
            CancellationToken cancellationToken) =>
        {
            if (request is null)
            {
                return DomainError.Validation("Тело запроса обязательно.").ToHttpResult();
            }

            var clearEmail = request.Email is not null && string.IsNullOrWhiteSpace(request.Email);
            var email = clearEmail ? null : request.Email;

            var result = await handler.HandleAsync(
                new UpdateMyProfileCommand(
                    DisplayName: request.DisplayName,
                    Email: email,
                    NotificationsEnabled: request.NotificationsEnabled,
                    ClearEmail: clearEmail),
                cancellationToken);

            return result.ToHttpResult(value => value.ToDto());
        })
        .RequireAuthorization()
        .WithSummary("Обновить отображаемое имя, email и настройки уведомлений текущего пользователя");

        api.MapGet("/wallet", async (
            IQueryHandler<GetMyWalletQuery, WalletSummaryReadModel> handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetMyWalletQuery(), cancellationToken);
            return result.ToHttpResult(value => value.ToDto());
        })
        .RequireAuthorization()
        .WithSummary("Получить баланс игровых баллов и историю операций (Ledger)");

        api.MapGet("/users/{username}", async (
            string username,
            [FromQuery] bool? portfolioMode,
            IQueryHandler<GetPublicUserProfileQuery, UserProfileReadModel> handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new GetPublicUserProfileQuery(username, portfolioMode ?? false),
                cancellationToken);

            return result.ToHttpResult(value => value.ToDto());
        })
        .AllowAnonymous()
        .WithSummary("Публичный профиль игрока и его трек-рекорд (винрейт, Brier Score, история)");

        api.MapGet("/leaderboard", async (
            [FromQuery] string? category,
            [FromQuery] int? limit,
            IQueryHandler<GetLeaderboardQuery, IReadOnlyList<LeaderboardEntryReadModel>> handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new GetLeaderboardQuery(category, limit),
                cancellationToken);

            return result.ToHttpResult(items => items.Select(item => item.ToDto()).ToList());
        })
        .AllowAnonymous()
        .WithSummary("Рейтинг игроков (общий и по категории по винрейту и очкам)");

        return app;
    }
}
