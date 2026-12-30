using Sporim.Domain.IdentityWallet.ValueObjects;

namespace Sporim.Infrastructure.Options;

public sealed class EmailDeliveryOptions
{
    public const string SectionName = "EmailDelivery";
    public const string ProviderNone = "None";
    public const string ProviderBrevo = "Brevo";
    public const string ProviderResend = "Resend";
    public const string ProviderEmailJs = "EmailJs";
    public const string DefaultFromName = "СПОРИМ";
    public const string DefaultBrevoApiUrl = "https://api.brevo.com/v3/smtp/email";
    public const string DefaultResendApiUrl = "https://api.resend.com/emails";
    public const string DefaultEmailJsApiUrl = "https://api.emailjs.com/api/v1.0/email/send";
    public const int DefaultTimeoutSeconds = 15;

    public string Provider { get; init; } = ProviderNone;
    public string? FromEmail { get; init; }
    public string FromName { get; init; } = DefaultFromName;
    public string? ApiKey { get; init; }
    public string? ApiUrl { get; init; }
    public string? EmailJsServiceId { get; init; }
    public string? EmailJsTemplateId { get; init; }
    public string? EmailJsPublicKey { get; init; }
    public string? EmailJsPrivateKey { get; init; }
    public int TimeoutSeconds { get; init; } = DefaultTimeoutSeconds;

    public string NormalizedProvider =>
        string.IsNullOrWhiteSpace(Provider) ? ProviderNone : Provider.Trim();

    public bool IsEnabled =>
        !string.Equals(NormalizedProvider, ProviderNone, StringComparison.OrdinalIgnoreCase);

    public string ResolvedApiUrl
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(ApiUrl))
            {
                return ApiUrl.Trim();
            }

            if (string.Equals(NormalizedProvider, ProviderBrevo, StringComparison.OrdinalIgnoreCase))
            {
                return DefaultBrevoApiUrl;
            }

            if (string.Equals(NormalizedProvider, ProviderResend, StringComparison.OrdinalIgnoreCase))
            {
                return DefaultResendApiUrl;
            }

            if (string.Equals(NormalizedProvider, ProviderEmailJs, StringComparison.OrdinalIgnoreCase))
            {
                return DefaultEmailJsApiUrl;
            }

            return string.Empty;
        }
    }

    public void Validate()
    {
        if (TimeoutSeconds <= 0)
        {
            throw new InvalidOperationException(
                "EmailDelivery:TimeoutSeconds должен быть положительным числом.");
        }

        var provider = NormalizedProvider;
        var isSupported =
            string.Equals(provider, ProviderNone, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(provider, ProviderBrevo, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(provider, ProviderResend, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(provider, ProviderEmailJs, StringComparison.OrdinalIgnoreCase);

        if (!isSupported)
        {
            throw new InvalidOperationException(
                $"EmailDelivery:Provider '{provider}' не поддерживается. Допустимы: None, Brevo, Resend, EmailJs.");
        }

        if (!IsEnabled)
        {
            return;
        }

        if (string.Equals(provider, ProviderEmailJs, StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(EmailJsServiceId))
            {
                throw new InvalidOperationException("EmailDelivery:EmailJsServiceId обязателен для провайдера 'EmailJs'.");
            }

            if (string.IsNullOrWhiteSpace(EmailJsTemplateId))
            {
                throw new InvalidOperationException("EmailDelivery:EmailJsTemplateId обязателен для провайдера 'EmailJs'.");
            }

            if (string.IsNullOrWhiteSpace(EmailJsPublicKey))
            {
                throw new InvalidOperationException("EmailDelivery:EmailJsPublicKey обязателен для провайдера 'EmailJs'.");
            }
        }
        else
        {
            if (EmailAddress.Create(FromEmail).IsFailure)
            {
                throw new InvalidOperationException(
                    "EmailDelivery:FromEmail обязателен и должен быть корректным email при включённом провайдере доставки.");
            }

            if (string.IsNullOrWhiteSpace(ApiKey))
            {
                throw new InvalidOperationException(
                    $"EmailDelivery:ApiKey обязателен для провайдера '{provider}'.");
            }
        }

        if (!Uri.TryCreate(ResolvedApiUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            throw new InvalidOperationException(
                $"EmailDelivery:ApiUrl '{ResolvedApiUrl}' должен быть корректным HTTP(S) URL.");
        }
    }
}
