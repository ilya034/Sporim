using Microsoft.AspNetCore.Mvc;
using Sporim.Api.Common;
using Sporim.Api.Contracts;
using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Features.Auth.Commands.OAuthLogin;
using Sporim.Application.Features.Auth.Commands.RequestEmailCode;
using Sporim.Application.Features.Auth.Commands.VerifyEmailCode;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Api.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/api/v1/auth")
            .WithTags("Auth")
            .RequireRateLimiting("auth");

        auth.MapPost("/oauth/{provider}", async (
            string provider,
            [FromBody] OAuthLoginRequest? request,
            ICommandHandler<OAuthLoginCommand, OAuthLoginResult> handler,
            CancellationToken cancellationToken) =>
        {
            if (request is null)
            {
                return DomainError.Validation("Тело запроса обязательно.").ToHttpResult();
            }

            var result = await handler.HandleAsync(
                new OAuthLoginCommand(provider, request.ExternalAuthToken),
                cancellationToken);

            return result.ToHttpResult(value => new OAuthLoginResponse(
                AccessToken: value.AccessToken,
                IsNewUser: value.IsNewUser,
                User: value.User.ToDto()));
        })
        .AllowAnonymous()
        .WithSummary("Вход в 1 клик через внешний провайдер (Telegram / VK)");

        auth.MapPost("/email/request-code", async (
            [FromBody] EmailRequestCodeRequest? request,
            ICommandHandler<RequestEmailCodeCommand, EmailCodeRequestedResult> handler,
            CancellationToken cancellationToken) =>
        {
            if (request is null)
            {
                return DomainError.Validation("Тело запроса обязательно.").ToHttpResult();
            }

            var result = await handler.HandleAsync(
                new RequestEmailCodeCommand(request.Email),
                cancellationToken);

            return result.ToHttpResult(value => new EmailRequestCodeResponse(
                CooldownSeconds: value.CooldownSeconds));
        })
        .AllowAnonymous()
        .WithSummary("Запрос одноразового кода на почту");

        auth.MapPost("/email/verify-code", async (
            [FromBody] EmailVerifyCodeRequest? request,
            ICommandHandler<VerifyEmailCodeCommand, EmailCodeVerifiedResult> handler,
            CancellationToken cancellationToken) =>
        {
            if (request is null)
            {
                return DomainError.Validation("Тело запроса обязательно.").ToHttpResult();
            }

            var result = await handler.HandleAsync(
                new VerifyEmailCodeCommand(request.Email, request.Code),
                cancellationToken);

            return result.ToHttpResult(value => new EmailVerifyCodeResponse(
                AccessToken: value.AccessToken,
                User: value.User.ToDto()));
        })
        .AllowAnonymous()
        .WithSummary("Подтверждение одноразового кода из письма и получение JWT");

        return app;
    }
}
