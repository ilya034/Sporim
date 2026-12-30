using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Sporim.Application;
using Sporim.Application.Abstractions.Data;
using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Abstractions.Security;
using Sporim.Application.Features.Auth;
using Sporim.Application.Features.Auth.Commands.OAuthLogin;
using Sporim.Application.Features.Auth.Commands.RequestEmailCode;
using Sporim.Application.Features.Auth.Commands.VerifyEmailCode;
using Sporim.Application.Features.ProfileWallet.Queries;
using Sporim.Domain.Analytics;
using Sporim.Domain.IdentityWallet;
using Sporim.Domain.IdentityWallet.Enums;
using Sporim.Domain.IdentityWallet.Repositories;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;
using Sporim.Infrastructure.Options;
using Sporim.Infrastructure.Services;
using Xunit;

namespace Sporim.Application.Tests.Auth;

public sealed class AuthHandlersAndServicesTests
{
    private const string TestSigningKey = "sporim-unit-test-jwt-signing-key-at-least-32-bytes-long";

    [Fact]
    public void AddApplication_RegistersAuthCommandHandlersAndValidators()
    {
        var services = new ServiceCollection();
        services.AddApplication();

        Assert.Contains(services, d => d.ServiceType == typeof(ICommandHandler<OAuthLoginCommand, OAuthLoginResult>));
        Assert.Contains(services, d => d.ServiceType == typeof(ICommandHandler<RequestEmailCodeCommand, EmailCodeRequestedResult>));
        Assert.Contains(services, d => d.ServiceType == typeof(ICommandHandler<VerifyEmailCodeCommand, EmailCodeVerifiedResult>));
    }

    [Fact]
    public async Task OAuthLogin_NewUser_CreatesUserWalletStatsAndReturnsValidJwt()
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 12, 16, 12, 0, 0, TimeSpan.Zero));
        var store = new InMemoryAuthStore();
        var jwtOptions = new JwtOptions { SigningKey = TestSigningKey };
        var jwtService = new JwtAuthTokenService(jwtOptions, clock);

        var handler = new OAuthLoginCommandHandler(
            new OAuthLoginCommandValidator(),
            new DevExternalAuthValidator(),
            store,
            store,
            store,
            store,
            jwtService,
            new NoOpUnitOfWork(),
            clock);

        var firstResult = await handler.HandleAsync(new OAuthLoginCommand("telegram", "tg:vanya_analyst"));
        Assert.True(firstResult.IsSuccess);
        Assert.True(firstResult.Value.IsNewUser);
        Assert.Equal(Wallet.DefaultWelcomeBonus, firstResult.Value.User.Balance);
        Assert.Equal("telegram_vanya_analyst", firstResult.Value.User.Username);
        Assert.Single(store.Users);
        Assert.Single(store.Wallets);
        Assert.Single(store.Stats);

        // Validate JWT signature and claims
        var tokenHandler = new JsonWebTokenHandler();
        var validation = await tokenHandler.ValidateTokenAsync(
            firstResult.Value.AccessToken,
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwtOptions.Issuer,
                ValidateAudience = true,
                ValidAudience = jwtOptions.Audience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestSigningKey)),
                ValidateLifetime = false
            });

        Assert.True(validation.IsValid);
        Assert.Equal(firstResult.Value.User.Id.Value.ToString(), validation.Claims[JwtRegisteredClaimNames.Sub]);
        Assert.Equal("user", validation.Claims["role"]);

        // Second login with same external token returns existing user
        var secondResult = await handler.HandleAsync(new OAuthLoginCommand("telegram", "tg:vanya_analyst"));
        Assert.True(secondResult.IsSuccess);
        Assert.False(secondResult.Value.IsNewUser);
        Assert.Equal(firstResult.Value.User.Id, secondResult.Value.User.Id);
        Assert.Single(store.Users);
    }

    [Fact]
    public async Task OAuthLogin_InvalidProviderOrToken_ReturnsExpectedErrors()
    {
        var clock = new FakeClock(DateTimeOffset.UtcNow);
        var store = new InMemoryAuthStore();
        var jwtService = new JwtAuthTokenService(new JwtOptions { SigningKey = TestSigningKey }, clock);

        var handler = new OAuthLoginCommandHandler(
            new OAuthLoginCommandValidator(),
            new DevExternalAuthValidator(),
            store,
            store,
            store,
            store,
            jwtService,
            new NoOpUnitOfWork(),
            clock);

        var badProvider = await handler.HandleAsync(new OAuthLoginCommand("github", "some-token"));
        Assert.True(badProvider.IsFailure);
        Assert.Equal(DomainErrorCode.ValidationError, badProvider.Error!.Code);

        var badToken = await handler.HandleAsync(new OAuthLoginCommand("vk", "invalid-token"));
        Assert.True(badToken.IsFailure);
        Assert.Equal(DomainErrorCode.Unauthorized, badToken.Error!.Code);
    }

    [Fact]
    public async Task EmailOtp_RequestAndVerify_EnforcesCooldownExpiryAndOneTimeUse()
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 12, 16, 12, 0, 0, TimeSpan.Zero));
        var otpOptions = new EmailOtpOptions
        {
            CooldownSeconds = 60,
            CodeLifetimeSeconds = 300,
            DevFixedCode = "482910"
        };
        var otpService = new InMemoryEmailOtpService(otpOptions, clock);
        var store = new InMemoryAuthStore();
        var jwtService = new JwtAuthTokenService(new JwtOptions { SigningKey = TestSigningKey }, clock);

        var requestHandler = new RequestEmailCodeCommandHandler(
            new RequestEmailCodeCommandValidator(),
            otpService);

        var verifyHandler = new VerifyEmailCodeCommandHandler(
            new VerifyEmailCodeCommandValidator(),
            otpService,
            store,
            store,
            store,
            store,
            jwtService,
            new NoOpUnitOfWork(),
            clock);

        // Request code
        var req1 = await requestHandler.HandleAsync(new RequestEmailCodeCommand("student@sporim.ru"));
        Assert.True(req1.IsSuccess);
        Assert.Equal(60, req1.Value.CooldownSeconds);

        // Immediate second request hits cooldown
        var req2 = await requestHandler.HandleAsync(new RequestEmailCodeCommand("student@sporim.ru"));
        Assert.True(req2.IsFailure);
        Assert.Equal(DomainErrorCode.ValidationError, req2.Error!.Code);

        // Wrong code fails
        var wrongVerify = await verifyHandler.HandleAsync(new VerifyEmailCodeCommand("student@sporim.ru", "000000"));
        Assert.True(wrongVerify.IsFailure);
        Assert.Equal(DomainErrorCode.ValidationError, wrongVerify.Error!.Code);

        // Correct code succeeds and creates user with welcome bonus and neutral username (no email leak)
        var okVerify = await verifyHandler.HandleAsync(new VerifyEmailCodeCommand("student@sporim.ru", "482910"));
        Assert.True(okVerify.IsSuccess);
        Assert.Equal(Wallet.DefaultWelcomeBonus, okVerify.Value.User.Balance);
        Assert.False(string.IsNullOrWhiteSpace(okVerify.Value.AccessToken));
        Assert.StartsWith("player_", okVerify.Value.User.Username);
        Assert.DoesNotContain("student", okVerify.Value.User.Username, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("student", okVerify.Value.User.DisplayName, StringComparison.OrdinalIgnoreCase);
        Assert.False(store.Users.Single().Notifications.MarketAndResultNotificationsEnabled);

        // Reusing same code fails (one-time)
        var replayVerify = await verifyHandler.HandleAsync(new VerifyEmailCodeCommand("student@sporim.ru", "482910"));
        Assert.True(replayVerify.IsFailure);
        Assert.Equal(DomainErrorCode.ValidationError, replayVerify.Error!.Code);

        // Request after cooldown + let it expire -> verification fails
        clock.Advance(TimeSpan.FromSeconds(61));
        var req3 = await requestHandler.HandleAsync(new RequestEmailCodeCommand("student@sporim.ru"));
        Assert.True(req3.IsSuccess);

        clock.Advance(TimeSpan.FromSeconds(301));
        var expiredVerify = await verifyHandler.HandleAsync(new VerifyEmailCodeCommand("student@sporim.ru", "482910"));
        Assert.True(expiredVerify.IsFailure);
        Assert.Equal(DomainErrorCode.ValidationError, expiredVerify.Error!.Code);
    }

    private sealed class FakeClock(DateTimeOffset utcNow) : IDateTimeProvider
    {
        public DateTimeOffset UtcNow { get; private set; } = utcNow;
        public void Advance(TimeSpan delta) => UtcNow = UtcNow.Add(delta);
    }

    private sealed class NoOpUnitOfWork : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);

        public Task<TResult> ExecuteInTransactionAsync<TResult>(
            Func<CancellationToken, Task<TResult>> action,
            CancellationToken cancellationToken = default) => action(cancellationToken);

        public Task ExecuteInTransactionAsync(
            Func<CancellationToken, Task> action,
            CancellationToken cancellationToken = default) => action(cancellationToken);
    }

    private sealed class InMemoryAuthStore :
        IUserRepository,
        IWalletRepository,
        IUserStatsRepository,
        IUserProfileReadRepository
    {
        public List<User> Users { get; } = [];
        public List<Wallet> Wallets { get; } = [];
        public List<UserStats> Stats { get; } = [];

        public Task<User?> GetByIdAsync(UserId id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Users.FirstOrDefault(u => u.Id == id));

        public Task<User?> GetByUsernameAsync(Username username, CancellationToken cancellationToken = default) =>
            Task.FromResult(Users.FirstOrDefault(u => u.Username == username));

        public Task<User?> GetByEmailAsync(EmailAddress email, CancellationToken cancellationToken = default) =>
            Task.FromResult(Users.FirstOrDefault(u => u.Email == email));

        public Task<User?> GetByExternalAuthAsync(
            ExternalAuthIdentity externalAuth,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Users.FirstOrDefault(u => u.ExternalAuth == externalAuth));

        public Task AddAsync(User user, CancellationToken cancellationToken = default)
        {
            Users.Add(user);
            return Task.CompletedTask;
        }

        public Task<Wallet?> GetByUserIdAsync(UserId userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Wallets.FirstOrDefault(w => w.UserId == userId));

        public Task<bool> HasLedgerEntryAsync(
            UserId userId,
            LedgerReason reason,
            LedgerReference reference,
            CancellationToken cancellationToken = default)
        {
            var wallet = Wallets.FirstOrDefault(w => w.UserId == userId);
            return Task.FromResult(wallet is not null && wallet.HasAppliedOperation(reason, reference));
        }

        public Task AddAsync(Wallet wallet, CancellationToken cancellationToken = default)
        {
            Wallets.Add(wallet);
            return Task.CompletedTask;
        }

        Task<UserStats?> IUserStatsRepository.GetByUserIdAsync(UserId userId, CancellationToken cancellationToken) =>
            Task.FromResult(Stats.FirstOrDefault(s => s.UserId == userId));

        public Task AddAsync(UserStats stats, CancellationToken cancellationToken = default)
        {
            Stats.Add(stats);
            return Task.CompletedTask;
        }

        public Task<UserProfileReadModel?> GetProfileByUserIdAsync(
            UserId userId,
            CancellationToken cancellationToken = default)
        {
            var user = Users.FirstOrDefault(u => u.Id == userId);
            if (user is null)
            {
                return Task.FromResult<UserProfileReadModel?>(null);
            }

            var wallet = Wallets.FirstOrDefault(w => w.UserId == userId);
            var stats = Stats.FirstOrDefault(s => s.UserId == userId);
            var statsModel = stats is null
                ? new UserStatsReadModel(0, 0, 0, 0m, null, 0, 0, PlayerRank.Novice)
                : new UserStatsReadModel(
                    stats.TotalPredictions,
                    stats.ResolvedPredictions,
                    stats.WinsCount,
                    stats.WinRate.Value,
                    stats.BrierScore?.Value,
                    stats.Streak.Current,
                    stats.Streak.Max,
                    stats.Rank);

            return Task.FromResult<UserProfileReadModel?>(new UserProfileReadModel(
                user.Id,
                user.Username.Value,
                user.DisplayName.Value,
                user.AvatarUrl,
                user.Role,
                wallet?.Balance.Value ?? 0L,
                statsModel,
                user.CreatedAtUtc));
        }

        public Task<UserProfileReadModel?> GetPublicProfileByUsernameAsync(
            string username,
            bool portfolioMode = false,
            CancellationToken cancellationToken = default)
        {
            var user = Users.FirstOrDefault(u =>
                string.Equals(u.Username.Value, username, StringComparison.OrdinalIgnoreCase));

            return user is null
                ? Task.FromResult<UserProfileReadModel?>(null)
                : GetProfileByUserIdAsync(user.Id, cancellationToken);
        }
    }
}
