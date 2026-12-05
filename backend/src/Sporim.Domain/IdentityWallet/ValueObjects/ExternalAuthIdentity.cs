using Sporim.Domain.IdentityWallet.Enums;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.IdentityWallet.ValueObjects;

public sealed record ExternalAuthIdentity
{
    public const int MaxExternalIdLength = 128;

    private ExternalAuthIdentity(AuthProvider provider, string externalId)
    {
        Provider = provider;
        ExternalId = externalId;
    }

    public AuthProvider Provider { get; }
    public string ExternalId { get; }

    public string CanonicalKey => $"{Provider.ToString().ToLowerInvariant()}:{ExternalId}";

    public static Result<ExternalAuthIdentity> Create(AuthProvider provider, string? externalId)
    {
        if (!Enum.IsDefined(provider))
        {
            return Result<ExternalAuthIdentity>.Failure(DomainError.Validation("provider",
                "Указан неизвестный провайдер авторизации."));
        }

        if (string.IsNullOrWhiteSpace(externalId))
        {
            return Result<ExternalAuthIdentity>.Failure(DomainError.Validation("externalId",
                "Внешний идентификатор авторизации обязателен."));
        }

        var trimmed = externalId.Trim();
        if (trimmed.Length > MaxExternalIdLength)
        {
            return Result<ExternalAuthIdentity>.Failure(DomainError.Validation(
                "externalId",
                $"Внешний идентификатор не должен превышать {MaxExternalIdLength} символов."));
        }

        return Result<ExternalAuthIdentity>.Success(new ExternalAuthIdentity(provider, trimmed));
    }
}
