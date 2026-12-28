using Sporim.Application.Abstractions.Data;
using Sporim.Application.Abstractions.Security;
using Sporim.Application.Features.ProfileWallet.Commands.UpdateMyProfile;
using Sporim.Application.Features.ProfileWallet.Queries;
using Sporim.Application.Features.ProfileWallet.Queries.GetLeaderboard;
using Sporim.Application.Features.ProfileWallet.Queries.GetPublicUserProfile;
using Sporim.Application.Features.Proofs.Queries;
using Sporim.Application.Features.Proofs.Queries.GetPublicProof;
using Sporim.Domain.Analytics;
using Sporim.Domain.Events.Enums;
using Sporim.Domain.IdentityWallet;
using Sporim.Domain.IdentityWallet.Enums;
using Sporim.Domain.IdentityWallet.Repositories;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;
using Xunit;

namespace Sporim.Application.Tests.ProfileWallet;

public sealed class ProfileProofsAndLeaderboardTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task GetPublicProof_WhenEmptyOrNotFound_ReturnsProofNotFound()
    {
        var repo = new FakeProofReadRepository();
        var handler = new GetPublicProofQueryHandler(repo, new FixedDateTimeProvider(FixedNow));

        var emptyResult = await handler.HandleAsync(new GetPublicProofQuery("   "));
        Assert.True(emptyResult.IsFailure);
        Assert.Equal(DomainErrorCode.ProofNotFound, emptyResult.Error!.Code);

        var missingResult = await handler.HandleAsync(new GetPublicProofQuery("abc12345"));
        Assert.True(missingResult.IsFailure);
        Assert.Equal(DomainErrorCode.ProofNotFound, missingResult.Error!.Code);
    }

    [Fact]
    public async Task GetPublicProof_WhenFound_TrimsCodeAndPassesClockUtcNow()
    {
        var expected = new PublicProofReadModel(
            ShortCode: "k9x2mP8q",
            Author: new ProofAuthorReadModel("vanya_analyst", "Ваня", null, PlayerRank.Strategist, 68.5m),
            Event: new ProofEventReadModel(EventId.New(), "final-match", "Финал", EventCategory.Esports, EventStatus.Open, FixedNow.AddDays(3)),
            OutcomeTitle: "Да",
            StakeAmount: 200,
            EstimatedProbability: 70,
            ThesisText: "Уверенная победа",
            CreatedAtUtc: FixedNow.AddHours(-2),
            OgImageUrl: null,
            Resolution: null,
            IsWin: null,
            CanceledAtUtc: null);

        var repo = new FakeProofReadRepository { ProofToReturn = expected };
        var handler = new GetPublicProofQueryHandler(repo, new FixedDateTimeProvider(FixedNow));

        var result = await handler.HandleAsync(new GetPublicProofQuery("  k9x2mP8q  "));

        Assert.True(result.IsSuccess);
        Assert.Equal("k9x2mP8q", repo.LastRequestedCode);
        Assert.Equal(FixedNow, repo.LastRequestedUtcNow);
        Assert.Equal(expected, result.Value);
    }

    [Fact]
    public async Task UpdateMyProfile_RequiresAuthenticationAndAtLeastOneField()
    {
        var userRepo = new InMemoryUserRepository();
        var profileRepo = new FakeUserProfileReadRepository(userRepo);
        var uow = new FakeUnitOfWork();
        var validator = new UpdateMyProfileCommandValidator();

        var anonymousHandler = new UpdateMyProfileCommandHandler(
            validator,
            new FakeCurrentUserContext(null),
            userRepo,
            profileRepo,
            uow,
            new FixedDateTimeProvider(FixedNow));

        var unauth = await anonymousHandler.HandleAsync(new UpdateMyProfileCommand(DisplayName: "Новое имя"));
        Assert.True(unauth.IsFailure);
        Assert.Equal(DomainErrorCode.Unauthorized, unauth.Error!.Code);

        var userId = UserId.New();
        var authHandler = new UpdateMyProfileCommandHandler(
            validator,
            new FakeCurrentUserContext(userId),
            userRepo,
            profileRepo,
            uow,
            new FixedDateTimeProvider(FixedNow));

        var emptyPayload = await authHandler.HandleAsync(new UpdateMyProfileCommand());
        Assert.True(emptyPayload.IsFailure);
        Assert.Equal(DomainErrorCode.ValidationError, emptyPayload.Error!.Code);

        var invalidEmail = await authHandler.HandleAsync(new UpdateMyProfileCommand(Email: "not-an-email"));
        Assert.True(invalidEmail.IsFailure);
        Assert.Equal(DomainErrorCode.ValidationError, invalidEmail.Error!.Code);
        Assert.Contains("email", invalidEmail.Error.FieldErrors!.Keys);
    }

    [Fact]
    public async Task UpdateMyProfile_UpdatesFieldsEnforcesEmailUniquenessAndExternalAuthInvariant()
    {
        var userRepo = new InMemoryUserRepository();
        var profileRepo = new FakeUserProfileReadRepository(userRepo);
        var uow = new FakeUnitOfWork();
        var validator = new UpdateMyProfileCommandValidator();

        var emailOnlyUser = User.RegisterWithEmail(
            UserId.New(),
            Username.Create("email_user").Value,
            DisplayName.Create("Иван").Value,
            EmailAddress.Create("ivan@sporim.ru").Value,
            FixedNow.AddDays(-1)).Value;

        var oauthUser = User.RegisterWithExternalAuth(
            UserId.New(),
            Username.Create("oauth_user").Value,
            DisplayName.Create("Олег").Value,
            ExternalAuthIdentity.Create(AuthProvider.Telegram, "tg_oleg").Value,
            FixedNow.AddDays(-1),
            EmailAddress.Create("oleg@sporim.ru").Value).Value;

        await userRepo.AddAsync(emailOnlyUser);
        await userRepo.AddAsync(oauthUser);

        var emailUserHandler = new UpdateMyProfileCommandHandler(
            validator,
            new FakeCurrentUserContext(emailOnlyUser.Id),
            userRepo,
            profileRepo,
            uow,
            new FixedDateTimeProvider(FixedNow));

        // 1. Duplicate email owned by another user -> rejected
        var duplicateResult = await emailUserHandler.HandleAsync(new UpdateMyProfileCommand(Email: "oleg@sporim.ru"));
        Assert.True(duplicateResult.IsFailure);
        Assert.Equal(DomainErrorCode.ValidationError, duplicateResult.Error!.Code);
        Assert.Contains("email", duplicateResult.Error.FieldErrors!.Keys);

        // 2. Clearing email for email-only user -> domain invariant failure
        var clearDenied = await emailUserHandler.HandleAsync(new UpdateMyProfileCommand(ClearEmail: true));
        Assert.True(clearDenied.IsFailure);
        Assert.Equal(DomainErrorCode.ValidationError, clearDenied.Error!.Code);
        Assert.Contains("email", clearDenied.Error.FieldErrors!.Keys);

        // 3. Valid update of displayName, email, and notificationsEnabled -> succeeds
        var updated = await emailUserHandler.HandleAsync(new UpdateMyProfileCommand(
            DisplayName: "Иван Обновлённый",
            Email: "ivan.new@sporim.ru",
            NotificationsEnabled: false));

        Assert.True(updated.IsSuccess);
        Assert.Equal("Иван Обновлённый", updated.Value.DisplayName);
        Assert.Equal("ivan.new@sporim.ru", updated.Value.Email);
        Assert.False(updated.Value.NotificationsEnabled);
        Assert.Equal(1, uow.SaveCalls);

        // 4. OAuth user can clear email
        var oauthUserHandler = new UpdateMyProfileCommandHandler(
            validator,
            new FakeCurrentUserContext(oauthUser.Id),
            userRepo,
            profileRepo,
            uow,
            new FixedDateTimeProvider(FixedNow));

        var cleared = await oauthUserHandler.HandleAsync(new UpdateMyProfileCommand(ClearEmail: true));
        Assert.True(cleared.IsSuccess);
        Assert.Null(cleared.Value.Email);
        Assert.Equal(2, uow.SaveCalls);
    }

    [Fact]
    public async Task GetPublicUserProfile_ReturnsNotFoundOrPublicProfileWithoutPrivateFields()
    {
        var userRepo = new InMemoryUserRepository();
        var user = User.RegisterWithEmail(
            UserId.New(),
            Username.Create("denis_quant").Value,
            DisplayName.Create("Денис").Value,
            EmailAddress.Create("denis@sporim.ru").Value,
            FixedNow).Value;
        await userRepo.AddAsync(user);

        var profileRepo = new FakeUserProfileReadRepository(userRepo);
        var handler = new GetPublicUserProfileQueryHandler(profileRepo);

        var missing = await handler.HandleAsync(new GetPublicUserProfileQuery("unknown_user"));
        Assert.True(missing.IsFailure);
        Assert.Equal(DomainErrorCode.UserNotFound, missing.Error!.Code);

        var found = await handler.HandleAsync(new GetPublicUserProfileQuery("denis_quant", PortfolioMode: true));
        Assert.True(found.IsSuccess);
        Assert.True(profileRepo.LastPortfolioMode);
        Assert.Null(found.Value.Email);
        Assert.Null(found.Value.NotificationsEnabled);
    }

    [Fact]
    public async Task GetLeaderboard_ValidatesCategoryAndLimitAndForwardsDefaults()
    {
        var repo = new FakeLeaderboardReadRepository();
        var handler = new GetLeaderboardQueryHandler(new GetLeaderboardQueryValidator(), repo);

        var badCategory = await handler.HandleAsync(new GetLeaderboardQuery(Category: "invalid_cat"));
        Assert.True(badCategory.IsFailure);
        Assert.Equal(DomainErrorCode.ValidationError, badCategory.Error!.Code);
        Assert.Contains("category", badCategory.Error.FieldErrors!.Keys);

        var badLimit = await handler.HandleAsync(new GetLeaderboardQuery(Limit: 500));
        Assert.True(badLimit.IsFailure);
        Assert.Equal(DomainErrorCode.ValidationError, badLimit.Error!.Code);
        Assert.Contains("limit", badLimit.Error.FieldErrors!.Keys);

        var validDefault = await handler.HandleAsync(new GetLeaderboardQuery());
        Assert.True(validDefault.IsSuccess);
        Assert.Null(repo.LastCategory);
        Assert.Equal(GetLeaderboardQueryValidator.DefaultLimit, repo.LastLimit);

        var validFiltered = await handler.HandleAsync(new GetLeaderboardQuery(Category: "macro", Limit: 10));
        Assert.True(validFiltered.IsSuccess);
        Assert.Equal(EventCategory.Macro, repo.LastCategory);
        Assert.Equal(10, repo.LastLimit);
    }

    private sealed class FixedDateTimeProvider(DateTimeOffset utcNow) : IDateTimeProvider
    {
        public DateTimeOffset UtcNow => utcNow;
    }

    private sealed class FakeCurrentUserContext(UserId? userId) : ICurrentUserContext
    {
        public bool IsAuthenticated => userId.HasValue;
        public UserId? UserId => userId;
        public UserRole? Role => userId.HasValue ? UserRole.User : null;
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int SaveCalls { get; private set; }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveCalls++;
            return Task.FromResult(1);
        }

        public Task<TResult> ExecuteInTransactionAsync<TResult>(
            Func<CancellationToken, Task<TResult>> action,
            CancellationToken cancellationToken = default)
        {
            return action(cancellationToken);
        }

        public Task ExecuteInTransactionAsync(
            Func<CancellationToken, Task> action,
            CancellationToken cancellationToken = default)
        {
            return action(cancellationToken);
        }
    }

    private sealed class InMemoryUserRepository : IUserRepository
    {
        private readonly Dictionary<UserId, User> _users = [];

        public Task<User?> GetByIdAsync(UserId id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_users.GetValueOrDefault(id));
        }

        public Task<User?> GetByUsernameAsync(Username username, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_users.Values.FirstOrDefault(u => u.Username == username));
        }

        public Task<User?> GetByEmailAsync(EmailAddress email, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_users.Values.FirstOrDefault(u => u.Email == email));
        }

        public Task<User?> GetByExternalAuthAsync(ExternalAuthIdentity externalAuth, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_users.Values.FirstOrDefault(u => u.ExternalAuth == externalAuth));
        }

        public Task AddAsync(User user, CancellationToken cancellationToken = default)
        {
            _users[user.Id] = user;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeUserProfileReadRepository(InMemoryUserRepository userRepo) : IUserProfileReadRepository
    {
        public bool LastPortfolioMode { get; private set; }

        public async Task<UserProfileReadModel?> GetProfileByUserIdAsync(UserId userId, CancellationToken cancellationToken = default)
        {
            var user = await userRepo.GetByIdAsync(userId, cancellationToken);
            if (user is null)
            {
                return null;
            }

            return new UserProfileReadModel(
                user.Id,
                user.Username.Value,
                user.DisplayName.Value,
                user.AvatarUrl,
                user.Role,
                1000,
                new UserStatsReadModel(0, 0, 0, 0m, null, 0, 0, PlayerRank.Novice),
                user.CreatedAtUtc,
                Email: user.Email?.Value,
                NotificationsEnabled: user.Notifications.MarketAndResultNotificationsEnabled);
        }

        public async Task<UserProfileReadModel?> GetPublicProfileByUsernameAsync(
            string username,
            bool portfolioMode = false,
            CancellationToken cancellationToken = default)
        {
            LastPortfolioMode = portfolioMode;
            var parsed = Username.Create(username);
            if (parsed.IsFailure)
            {
                return null;
            }

            var user = await userRepo.GetByUsernameAsync(parsed.Value, cancellationToken);
            if (user is null)
            {
                return null;
            }

            return new UserProfileReadModel(
                user.Id,
                user.Username.Value,
                user.DisplayName.Value,
                user.AvatarUrl,
                user.Role,
                1000,
                new UserStatsReadModel(0, 0, 0, 0m, null, 0, 0, PlayerRank.Novice),
                user.CreatedAtUtc);
        }
    }

    private sealed class FakeProofReadRepository : IProofReadRepository
    {
        public PublicProofReadModel? ProofToReturn { get; init; }
        public string? LastRequestedCode { get; private set; }
        public DateTimeOffset? LastRequestedUtcNow { get; private set; }

        public Task<PublicProofReadModel?> GetByShortCodeAsync(
            string shortCode,
            DateTimeOffset utcNow,
            CancellationToken cancellationToken = default)
        {
            LastRequestedCode = shortCode;
            LastRequestedUtcNow = utcNow;
            return Task.FromResult(ProofToReturn);
        }
    }

    private sealed class FakeLeaderboardReadRepository : ILeaderboardReadRepository
    {
        public EventCategory? LastCategory { get; private set; }
        public int LastLimit { get; private set; }

        public Task<IReadOnlyList<LeaderboardEntryReadModel>> GetLeaderboardAsync(
            EventCategory? category = null,
            int limit = 50,
            CancellationToken cancellationToken = default)
        {
            LastCategory = category;
            LastLimit = limit;
            IReadOnlyList<LeaderboardEntryReadModel> empty = [];
            return Task.FromResult(empty);
        }
    }
}
