using System.Text.RegularExpressions;
using Sporim.Domain.IdentityWallet.Repositories;
using Sporim.Domain.IdentityWallet.ValueObjects;

namespace Sporim.Application.Features.Auth;

internal static partial class AuthUsernameHelper
{
    public static async Task<Username> GenerateUniqueAsync(
        string? rawBase,
        IUserRepository userRepository,
        CancellationToken cancellationToken)
    {
        var sanitized = SanitizeBase(rawBase);
        var candidate = EnsureLength(sanitized);

        var firstCandidate = Username.Create(candidate).Value;
        if (await userRepository.GetByUsernameAsync(firstCandidate, cancellationToken) is null)
        {
            return firstCandidate;
        }

        for (var attempt = 1; attempt <= 20; attempt++)
        {
            var suffix = $"_{attempt}";
            var prefixMax = Username.MaxLength - suffix.Length;
            var trimmedBase = candidate.Length > prefixMax ? candidate[..prefixMax] : candidate;
            var numbered = Username.Create($"{trimmedBase}{suffix}").Value;

            if (await userRepository.GetByUsernameAsync(numbered, cancellationToken) is null)
            {
                return numbered;
            }
        }

        var randomSuffix = $"_{Guid.NewGuid():N}"[..9];
        var fallbackPrefixMax = Username.MaxLength - randomSuffix.Length;
        var fallbackPrefix = candidate.Length > fallbackPrefixMax ? candidate[..fallbackPrefixMax] : candidate;
        return Username.Create($"{fallbackPrefix}{randomSuffix}").Value;
    }

    private static string SanitizeBase(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return "player";
        }

        var lower = raw.Trim().ToLowerInvariant();
        var cleaned = NonUsernameCharsRegex().Replace(lower, "_");
        cleaned = RepeatedUnderscoreRegex().Replace(cleaned, "_").Trim('_');

        return string.IsNullOrWhiteSpace(cleaned) ? "player" : cleaned;
    }

    private static string EnsureLength(string value)
    {
        if (value.Length < Username.MinLength)
        {
            value = $"{value}_user";
        }

        return value.Length > Username.MaxLength
            ? value[..Username.MaxLength]
            : value;
    }

    [GeneratedRegex("[^a-z0-9_]+", RegexOptions.CultureInvariant)]
    private static partial Regex NonUsernameCharsRegex();

    [GeneratedRegex("_{2,}", RegexOptions.CultureInvariant)]
    private static partial Regex RepeatedUnderscoreRegex();
}
