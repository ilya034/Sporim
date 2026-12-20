using FluentValidation;

namespace Sporim.Application.Features.Auth.Commands.OAuthLogin;

public sealed class OAuthLoginCommandValidator : AbstractValidator<OAuthLoginCommand>
{
    public OAuthLoginCommandValidator()
    {
        RuleFor(x => x.Provider)
            .NotEmpty()
            .WithMessage("Укажите OAuth-провайдер.")
            .Must(IsSupportedProvider)
            .WithMessage("Поддерживаются только провайдеры telegram и vk.");

        RuleFor(x => x.ExternalAuthToken)
            .NotEmpty()
            .WithMessage("Поле externalAuthToken обязательно.")
            .MaximumLength(2048)
            .WithMessage("Токен внешней авторизации слишком длинный.");
    }

    private static bool IsSupportedProvider(string? provider)
    {
        if (string.IsNullOrWhiteSpace(provider))
        {
            return false;
        }

        var normalized = provider.Trim().ToLowerInvariant();
        return normalized is "telegram" or "vk";
    }
}
