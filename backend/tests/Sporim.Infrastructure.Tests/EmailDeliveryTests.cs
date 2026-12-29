using System.Net;
using System.Text.Json;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Results;
using Sporim.Infrastructure.Options;
using Sporim.Infrastructure.Services;
using Xunit;

namespace Sporim.Infrastructure.Tests;

public sealed class EmailDeliveryTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 29, 15, 0, 0, TimeSpan.Zero);

    [Fact]
    public void EmailDeliveryOptions_Validate_ChecksProviderAndRequiredFields()
    {
        new EmailDeliveryOptions { Provider = "None" }.Validate();

        new EmailDeliveryOptions
        {
            Provider = "Brevo",
            FromEmail = "noreply@example.com",
            ApiKey = "xkeysib-test-key"
        }.Validate();

        new EmailDeliveryOptions
        {
            Provider = "Resend",
            FromEmail = "noreply@example.com",
            ApiKey = "re_test_key"
        }.Validate();

        new EmailDeliveryOptions
        {
            Provider = "EmailJs",
            EmailJsServiceId = "service_123",
            EmailJsTemplateId = "template_456",
            EmailJsPublicKey = "pub_789",
            EmailJsPrivateKey = "priv_abc"
        }.Validate();

        Assert.Throws<InvalidOperationException>(() =>
            new EmailDeliveryOptions { Provider = "EmailJs", EmailJsTemplateId = "t", EmailJsPublicKey = "p" }.Validate());

        Assert.Throws<InvalidOperationException>(() =>
            new EmailDeliveryOptions { Provider = "Unknown" }.Validate());

        Assert.Throws<InvalidOperationException>(() =>
            new EmailDeliveryOptions { Provider = "Brevo", ApiKey = "key" }.Validate());

        Assert.Throws<InvalidOperationException>(() =>
            new EmailDeliveryOptions { Provider = "Brevo", FromEmail = "a@b.com" }.Validate());

        Assert.Throws<InvalidOperationException>(() =>
            new EmailDeliveryOptions
            {
                Provider = "Brevo",
                FromEmail = "a@b.com",
                ApiKey = "key",
                ApiUrl = "ftp://invalid"
            }.Validate());

        Assert.Throws<InvalidOperationException>(() =>
            new EmailDeliveryOptions { TimeoutSeconds = 0 }.Validate());
    }

    [Fact]
    public async Task HttpEmailOtpSender_Brevo_SendsExpectedHeadersAndJsonPayload()
    {
        HttpRequestMessage? captured = null;
        string? capturedBody = null;
        using var handler = new StubHttpMessageHandler(async (req, ct) =>
        {
            captured = req;
            capturedBody = await req.Content!.ReadAsStringAsync(ct);
            return new HttpResponseMessage(HttpStatusCode.Created)
            {
                Content = new StringContent("""{"messageId":"<msg-1@brevo>"}""")
            };
        });
        using var client = new HttpClient(handler);
        using var sender = new HttpEmailOtpSender(
            new EmailDeliveryOptions
            {
                Provider = "Brevo",
                FromEmail = "sender@gmail.com",
                FromName = "СПОРИМ",
                ApiKey = "xkeysib-secret"
            },
            httpClient: client);

        var result = await sender.SendOtpAsync(
            EmailAddress.Create("player@example.com").Value,
            "739201",
            TimeSpan.FromMinutes(10));

        Assert.True(result.IsSuccess);
        Assert.NotNull(captured);
        Assert.Equal(HttpMethod.Post, captured!.Method);
        Assert.Equal(EmailDeliveryOptions.DefaultBrevoApiUrl, captured.RequestUri!.ToString());
        Assert.Equal("xkeysib-secret", captured.Headers.GetValues("api-key").Single());

        using var doc = JsonDocument.Parse(capturedBody!);
        Assert.Equal("sender@gmail.com", doc.RootElement.GetProperty("sender").GetProperty("email").GetString());
        Assert.Equal("СПОРИМ", doc.RootElement.GetProperty("sender").GetProperty("name").GetString());
        Assert.Equal("player@example.com", doc.RootElement.GetProperty("to")[0].GetProperty("email").GetString());
        Assert.Contains("739201", doc.RootElement.GetProperty("subject").GetString());
        Assert.Contains("739201", doc.RootElement.GetProperty("textContent").GetString());
        Assert.Contains("739201", doc.RootElement.GetProperty("htmlContent").GetString());
    }

    [Fact]
    public async Task HttpEmailOtpSender_Resend_SendsBearerHeaderAndJsonPayload()
    {
        HttpRequestMessage? captured = null;
        string? capturedBody = null;
        using var handler = new StubHttpMessageHandler(async (req, ct) =>
        {
            captured = req;
            capturedBody = await req.Content!.ReadAsStringAsync(ct);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"id":"re_123"}""")
            };
        });
        using var client = new HttpClient(handler);
        using var sender = new HttpEmailOtpSender(
            new EmailDeliveryOptions
            {
                Provider = "Resend",
                FromEmail = "noreply@sporim.ru",
                FromName = "СПОРИМ",
                ApiKey = "re_secret"
            },
            httpClient: client);

        var result = await sender.SendOtpAsync(
            EmailAddress.Create("player@example.com").Value,
            "654321",
            TimeSpan.FromMinutes(10));

        Assert.True(result.IsSuccess);
        Assert.NotNull(captured);
        Assert.Equal(EmailDeliveryOptions.DefaultResendApiUrl, captured!.RequestUri!.ToString());
        Assert.Equal("Bearer", captured.Headers.Authorization!.Scheme);
        Assert.Equal("re_secret", captured.Headers.Authorization.Parameter);

        using var doc = JsonDocument.Parse(capturedBody!);
        Assert.Equal("СПОРИМ <noreply@sporim.ru>", doc.RootElement.GetProperty("from").GetString());
        Assert.Equal("player@example.com", doc.RootElement.GetProperty("to")[0].GetString());
        Assert.Contains("654321", doc.RootElement.GetProperty("text").GetString());
    }

    [Fact]
    public async Task HttpEmailOtpSender_EmailJs_SendsTemplatePayloadWithAccessToken()
    {
        HttpRequestMessage? captured = null;
        string? capturedBody = null;
        using var handler = new StubHttpMessageHandler(async (req, ct) =>
        {
            captured = req;
            capturedBody = await req.Content!.ReadAsStringAsync(ct);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("OK")
            };
        });
        using var client = new HttpClient(handler);
        using var sender = new HttpEmailOtpSender(
            new EmailDeliveryOptions
            {
                Provider = "EmailJs",
                FromName = "СПОРИМ",
                EmailJsServiceId = "service_sporim",
                EmailJsTemplateId = "template_otp",
                EmailJsPublicKey = "public_key_123",
                EmailJsPrivateKey = "private_key_456"
            },
            httpClient: client);

        var result = await sender.SendOtpAsync(
            EmailAddress.Create("player@example.com").Value,
            "908172",
            TimeSpan.FromMinutes(10));

        Assert.True(result.IsSuccess);
        Assert.NotNull(captured);
        Assert.Equal(EmailDeliveryOptions.DefaultEmailJsApiUrl, captured!.RequestUri!.ToString());

        using var doc = JsonDocument.Parse(capturedBody!);
        Assert.Equal("service_sporim", doc.RootElement.GetProperty("service_id").GetString());
        Assert.Equal("template_otp", doc.RootElement.GetProperty("template_id").GetString());
        Assert.Equal("public_key_123", doc.RootElement.GetProperty("user_id").GetString());
        Assert.Equal("private_key_456", doc.RootElement.GetProperty("accessToken").GetString());
        var templateParams = doc.RootElement.GetProperty("template_params");
        Assert.Equal("player@example.com", templateParams.GetProperty("email").GetString());
        Assert.Equal("player@example.com", templateParams.GetProperty("to_email").GetString());
        Assert.Equal("908172", templateParams.GetProperty("passcode").GetString());
        Assert.Equal("908172", templateParams.GetProperty("code").GetString());
        Assert.Equal(10, templateParams.GetProperty("lifetime_minutes").GetInt32());
    }

    [Fact]
    public async Task InMemoryEmailOtpService_WhenDeliveryFails_RollsBackEntryAndCooldown()
    {
        var shouldFail = true;
        var deliveredCodes = new List<string>();
        var sender = new FakeEmailOtpSender((_, code) =>
        {
            if (shouldFail)
            {
                return Result.Failure(DomainError.Internal("SMTP/HTTP error"));
            }

            deliveredCodes.Add(code);
            return Result.Success();
        });

        var service = new InMemoryEmailOtpService(
            new EmailOtpOptions { CooldownSeconds = 60, CodeLifetimeSeconds = 600 },
            new FixedDateTimeProvider(Now),
            emailSender: sender);

        var email = EmailAddress.Create("user@example.com").Value;

        var firstAttempt = await service.RequestCodeAsync(email);
        Assert.True(firstAttempt.IsFailure);
        Assert.Equal(DomainErrorCode.InternalError, firstAttempt.Error!.Code);

        // Immediately retrying must succeed without hitting cooldown because the failed entry was rolled back.
        shouldFail = false;
        var secondAttempt = await service.RequestCodeAsync(email);
        Assert.True(secondAttempt.IsSuccess);
        Assert.Single(deliveredCodes);

        var verify = await service.VerifyCodeAsync(email, deliveredCodes[0]);
        Assert.True(verify.IsSuccess);
    }

    private sealed class FixedDateTimeProvider(DateTimeOffset utcNow) : IDateTimeProvider
    {
        public DateTimeOffset UtcNow => utcNow;
    }

    private sealed class FakeEmailOtpSender(Func<EmailAddress, string, Result> handler) : IEmailOtpSender
    {
        public bool IsExternalDeliveryEnabled => true;

        public Task<Result> SendOtpAsync(
            EmailAddress recipient,
            string code,
            TimeSpan lifetime,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(handler(recipient, code));
        }
    }

    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            return handler(request, cancellationToken);
        }
    }
}
