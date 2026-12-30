using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Primitives.Results;
using Sporim.Infrastructure.Options;

namespace Sporim.Infrastructure.Services;

internal sealed class HttpEmailOtpSender : IEmailOtpSender, IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly EmailDeliveryOptions _options;
    private readonly HttpClient _httpClient;
    private readonly bool _ownsHttpClient;
    private readonly ILogger<HttpEmailOtpSender>? _logger;

    public HttpEmailOtpSender(
        EmailDeliveryOptions options,
        ILogger<HttpEmailOtpSender>? logger = null,
        HttpClient? httpClient = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.Validate();

        if (!options.IsEnabled)
        {
            throw new InvalidOperationException("HttpEmailOtpSender требует включённый EmailDelivery:Provider.");
        }

        _options = options;
        _logger = logger;

        if (httpClient is not null)
        {
            _httpClient = httpClient;
            _ownsHttpClient = false;
        }
        else
        {
            var handler = new SocketsHttpHandler
            {
                PooledConnectionLifetime = TimeSpan.FromMinutes(2)
            };
            _httpClient = new HttpClient(handler)
            {
                Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds)
            };
            _ownsHttpClient = true;
        }
    }

    public bool IsExternalDeliveryEnabled => true;

    public async Task<Result> SendOtpAsync(
        EmailAddress recipient,
        string code,
        TimeSpan lifetime,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(recipient);

        var minutes = Math.Max(1, (int)Math.Ceiling(lifetime.TotalMinutes));
        var subject = $"Код входа в СПОРИМ: {code}";
        var textContent =
            $"Ваш одноразовый код для входа в СПОРИМ: {code}\n\n" +
            $"Код действует {minutes} мин. Если вы не запрашивали вход, просто проигнорируйте это письмо.";
        var htmlContent =
            $"<div style=\"font-family:Segoe UI,Arial,sans-serif;max-width:480px;margin:0 auto;padding:24px;background:#0b0c0f;color:#f7f7f5;border-radius:14px;\">" +
            $"<h2 style=\"margin:0 0 12px;color:#ff8d4d;\">СПОРИМ</h2>" +
            $"<p style=\"margin:0 0 16px;color:#a3a6b2;\">Ваш одноразовый код для входа в аккаунт:</p>" +
            $"<div style=\"font-size:32px;font-weight:700;letter-spacing:6px;padding:14px 18px;background:#15171d;border:1px solid #3a3e48;border-radius:10px;text-align:center;color:#f7f7f5;\">{code}</div>" +
            $"<p style=\"margin:16px 0 0;font-size:13px;color:#9296a3;\">Код действует {minutes} мин. Если вы не запрашивали вход, просто проигнорируйте это письмо.</p>" +
            $"</div>";

        using var request = BuildRequest(recipient.Value, code, minutes, subject, textContent, htmlContent);

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                _logger?.LogInformation(
                    "Email OTP sent to {Recipient} via {Provider}.",
                    MaskEmail(recipient.Value),
                    _options.NormalizedProvider);
                return Result.Success();
            }

            var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
            if (errorBody.Length > 500)
            {
                errorBody = errorBody[..500];
            }

            _logger?.LogError(
                "Email OTP delivery via {Provider} failed with HTTP {StatusCode}: {Body}",
                _options.NormalizedProvider,
                (int)response.StatusCode,
                errorBody);

            return Result.Failure(DomainError.Internal(
                "Не удалось отправить письмо с кодом подтверждения. Попробуйте позже."));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger?.LogError(
                ex,
                "Email OTP delivery via {Provider} threw an exception.",
                _options.NormalizedProvider);

            return Result.Failure(DomainError.Internal(
                "Не удалось отправить письмо с кодом подтверждения. Попробуйте позже."));
        }
    }

    private HttpRequestMessage BuildRequest(
        string recipientEmail,
        string code,
        int lifetimeMinutes,
        string subject,
        string textContent,
        string htmlContent)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, _options.ResolvedApiUrl);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        var fromName = string.IsNullOrWhiteSpace(_options.FromName)
            ? EmailDeliveryOptions.DefaultFromName
            : _options.FromName.Trim();

        if (string.Equals(_options.NormalizedProvider, EmailDeliveryOptions.ProviderEmailJs, StringComparison.OrdinalIgnoreCase))
        {
            var privateKey = !string.IsNullOrWhiteSpace(_options.EmailJsPrivateKey)
                ? _options.EmailJsPrivateKey.Trim()
                : (!string.IsNullOrWhiteSpace(_options.ApiKey) ? _options.ApiKey.Trim() : null);

            var payload = new Dictionary<string, object?>
            {
                ["service_id"] = _options.EmailJsServiceId!.Trim(),
                ["template_id"] = _options.EmailJsTemplateId!.Trim(),
                ["user_id"] = _options.EmailJsPublicKey!.Trim(),
                ["template_params"] = new Dictionary<string, object>
                {
                    ["to_email"] = recipientEmail,
                    ["email"] = recipientEmail,
                    ["passcode"] = code,
                    ["code"] = code,
                    ["time"] = $"{lifetimeMinutes} мин.",
                    ["lifetime_minutes"] = lifetimeMinutes,
                    ["subject"] = subject,
                    ["message"] = textContent,
                    ["from_name"] = fromName
                }
            };

            if (!string.IsNullOrWhiteSpace(privateKey))
            {
                payload["accessToken"] = privateKey;
            }

            request.Content = JsonContent.Create(payload, options: JsonOptions);
            return request;
        }

        var fromEmail = _options.FromEmail!.Trim();

        if (string.Equals(_options.NormalizedProvider, EmailDeliveryOptions.ProviderBrevo, StringComparison.OrdinalIgnoreCase))
        {
            request.Headers.Add("api-key", _options.ApiKey!.Trim());
            request.Content = JsonContent.Create(
                new
                {
                    sender = new { email = fromEmail, name = fromName },
                    to = new[] { new { email = recipientEmail } },
                    subject,
                    textContent,
                    htmlContent
                },
                options: JsonOptions);
            return request;
        }

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey!.Trim());
        request.Content = JsonContent.Create(
            new
            {
                from = $"{fromName} <{fromEmail}>",
                to = new[] { recipientEmail },
                subject,
                text = textContent,
                html = htmlContent
            },
            options: JsonOptions);
        return request;
    }

    private static string MaskEmail(string email)
    {
        var atIndex = email.IndexOf('@');
        if (atIndex <= 0)
        {
            return "***";
        }

        var localPrefix = email[..1];
        return $"{localPrefix}***{email[atIndex..]}";
    }

    public void Dispose()
    {
        if (_ownsHttpClient)
        {
            _httpClient.Dispose();
        }
    }
}
