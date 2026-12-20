using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Sporim.Api.Contracts;
using Sporim.Infrastructure.Persistence;
using Xunit;

namespace Sporim.Api.Tests.Integration;

public sealed class AuthApiIntegrationTests(PostgresApiFactory factory)
    : IClassFixture<PostgresApiFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    [Fact]
    public async Task OAuthTelegram_RegistersUserInPostgresAndReusesOnSecondLogin()
    {
        using var client = factory.CreateClient();

        var firstResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/oauth/telegram",
            new OAuthLoginRequest("tg:integration_vanya"));

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        var firstPayload = await firstResponse.Content.ReadFromJsonAsync<OAuthLoginResponse>(JsonOptions);
        Assert.NotNull(firstPayload);
        Assert.True(firstPayload.IsNewUser);
        Assert.False(string.IsNullOrWhiteSpace(firstPayload.AccessToken));
        Assert.Equal(1000, firstPayload.User.Balance);
        Assert.Equal(Role.User, firstPayload.User.Role);
        Assert.Equal("novice", firstPayload.User.Stats.RankCode);

        // Verify JWT signature against the configured signing key
        var tokenHandler = new JsonWebTokenHandler();
        var validation = await tokenHandler.ValidateTokenAsync(
            firstPayload.AccessToken,
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = "sporim.api",
                ValidateAudience = true,
                ValidAudience = "sporim.client",
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(PostgresApiFactory.TestJwtSigningKey)),
                ValidateLifetime = true
            });
        Assert.True(validation.IsValid);
        Assert.Equal(firstPayload.User.Id.ToString(), validation.Claims[JwtRegisteredClaimNames.Sub]);

        // Verify persisted rows in PostgreSQL
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SporimDbContext>();
            var userId = firstPayload.User.Id;

            var dbUser = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
            var dbWallet = await db.Wallets.AsNoTracking().FirstOrDefaultAsync(w => w.UserId == userId);
            var dbLedger = await db.LedgerEntries.AsNoTracking().Where(l => l.UserId == userId).ToListAsync();
            var dbStats = await db.UserStats.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == userId);
            var outboxCount = await db.OutboxMessages.AsNoTracking().CountAsync();

            Assert.NotNull(dbUser);
            Assert.NotNull(dbWallet);
            Assert.Equal(1000, dbWallet.Balance);
            Assert.Single(dbLedger);
            Assert.Equal(1000, dbLedger[0].AmountDelta);
            Assert.NotNull(dbStats);
            Assert.True(outboxCount >= 1);
        }

        // Second login with same token returns isNewUser = false
        var secondResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/oauth/telegram",
            new OAuthLoginRequest("tg:integration_vanya"));

        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);

        var secondPayload = await secondResponse.Content.ReadFromJsonAsync<OAuthLoginResponse>(JsonOptions);
        Assert.NotNull(secondPayload);
        Assert.False(secondPayload.IsNewUser);
        Assert.Equal(firstPayload.User.Id, secondPayload.User.Id);
    }

    [Fact]
    public async Task OAuth_InvalidProviderAndInvalidToken_ReturnUnifiedApiErrors()
    {
        using var client = factory.CreateClient();

        var badProviderResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/oauth/unsupported",
            new OAuthLoginRequest("some-token"));

        Assert.Equal(HttpStatusCode.BadRequest, badProviderResponse.StatusCode);
        var badProviderError = await badProviderResponse.Content.ReadFromJsonAsync<ApiError>(JsonOptions);
        Assert.NotNull(badProviderError);
        Assert.Equal(ErrorCode.ValidationError, badProviderError.Code);

        var badTokenResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/oauth/vk",
            new OAuthLoginRequest("invalid-token"));

        Assert.Equal(HttpStatusCode.Unauthorized, badTokenResponse.StatusCode);
        var badTokenError = await badTokenResponse.Content.ReadFromJsonAsync<ApiError>(JsonOptions);
        Assert.NotNull(badTokenError);
        Assert.Equal(ErrorCode.Unauthorized, badTokenError.Code);
    }

    [Fact]
    public async Task EmailOtpFlow_RequestVerifyAndReplayProtection_WorksEndToEndWithPostgres()
    {
        using var client = factory.CreateClient();
        const string email = "integration_student@sporim.ru";

        // 1. Request code
        var requestResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/email/request-code",
            new EmailRequestCodeRequest(email));

        Assert.Equal(HttpStatusCode.OK, requestResponse.StatusCode);
        var requestPayload = await requestResponse.Content.ReadFromJsonAsync<EmailRequestCodeResponse>(JsonOptions);
        Assert.NotNull(requestPayload);
        Assert.Equal(60, requestPayload.CooldownSeconds);

        // 2. Invalid code returns 400 VALIDATION_ERROR
        var badVerifyResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/email/verify-code",
            new EmailVerifyCodeRequest(email, "000000"));

        Assert.Equal(HttpStatusCode.BadRequest, badVerifyResponse.StatusCode);
        var badVerifyError = await badVerifyResponse.Content.ReadFromJsonAsync<ApiError>(JsonOptions);
        Assert.NotNull(badVerifyError);
        Assert.Equal(ErrorCode.ValidationError, badVerifyError.Code);

        // 3. Valid code returns JWT and creates user with welcome bonus
        var okVerifyResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/email/verify-code",
            new EmailVerifyCodeRequest(email, PostgresApiFactory.TestFixedOtpCode));

        Assert.Equal(HttpStatusCode.OK, okVerifyResponse.StatusCode);
        var okPayload = await okVerifyResponse.Content.ReadFromJsonAsync<EmailVerifyCodeResponse>(JsonOptions);
        Assert.NotNull(okPayload);
        Assert.False(string.IsNullOrWhiteSpace(okPayload.AccessToken));
        Assert.Equal(1000, okPayload.User.Balance);
        Assert.Equal(Role.User, okPayload.User.Role);

        // 4. Replaying the same OTP code fails (one-time code)
        var replayResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/email/verify-code",
            new EmailVerifyCodeRequest(email, PostgresApiFactory.TestFixedOtpCode));

        Assert.Equal(HttpStatusCode.BadRequest, replayResponse.StatusCode);
    }
}
