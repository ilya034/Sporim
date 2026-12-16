using System.Text.RegularExpressions;
using Sporim.Application.Features.Auth;
using Sporim.Domain.IdentityWallet.Enums;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Infrastructure.Services;

/// <summary>
/// Development-only external OAuth validator for Telegram and VK.
/// Accepts arbitrary non-empty tokens (rejecting "invalid" / "invalid-token")
/// and deterministically derives a user profile.
/// </summary>
internal sealed partial class DevExternalAuthValidator : IExternalAuthValidator
{
    public Task<Result<ExternalAuthProfile>> ValidateAsync(
        AuthProvider provider,
        string externalAuthToken,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(provider))
        {
            return Task.FromResult(Result<ExternalAuthProfile>.Failure(
                DomainError.Validation("provider", "Поддерживаются только провайдеры telegram и vk.")));
        }

        if (string.IsNullOrWhiteSpace(externalAuthToken))
        {
            return Task.FromResult(Result<ExternalAuthProfile>.Failure(
                DomainError.Validation("externalAuthToken", "Поле externalAuthToken обязательно.")));
        }

        var trimmed = externalAuthToken.Trim();
        if (string.Equals(trimmed, "invalid", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(trimmed, "invalid-token", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(Result<ExternalAuthProfile>.Failure(
                DomainError.Unauthorized("Недействительный токен внешней авторизации.")));
        }

        var providerPrefix = provider.ToString().ToLowerInvariant();
        var externalId = StripKnownPrefix(trimmed, providerPrefix);

        var cleanSuffix = NonAlphanumericRegex().Replace(externalId, string.Empty);
        if (string.IsNullOrWhiteSpace(cleanSuffix))
        {
            cleanSuffix = "player";
        }
        else if (cleanSuffix.Length > 16)
        {
            cleanSuffix = cleanSuffix[..16];
        }

        var suggestedUsername = $"{providerPrefix}_{cleanSuffix}".ToLowerInvariant();
        var displayName = $"Игрок {cleanSuffix}";
        var avatarUrl = $"https://api.dicebear.com/9.x/bottts/svg?seed={suggestedUsername}";

        var profile = new ExternalAuthProfile(
            Provider: provider,
            ExternalId: externalId,
            SuggestedUsername: suggestedUsername,
            DisplayName: displayName,
            Email: null,
            AvatarUrl: avatarUrl);

        return Task.FromResult(Result<ExternalAuthProfile>.Success(profile));
    }

    private static string StripKnownPrefix(string token, string providerPrefix)
    {
        if (token.StartsWith($"{providerPrefix}:", StringComparison.OrdinalIgnoreCase))
        {
            var stripped = token[(providerPrefix.Length + 1)..].Trim();
            if (!string.IsNullOrWhiteSpace(stripped))
            {
                return stripped;
            }
        }

        if (providerPrefix == "telegram" && token.StartsWith("tg:", StringComparison.OrdinalIgnoreCase))
        {
            var stripped = token[3..].Trim();
            if (!string.IsNullOrWhiteSpace(stripped))
            {
                return stripped;
            }
        }

        return token;
    }

    [GeneratedRegex("[^a-zA-Z0-9_]", RegexOptions.CultureInvariant)]
    private static partial Regex NonAlphanumericRegex();
}
