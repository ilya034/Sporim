using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sporim.Api.Contracts;
using Sporim.Application.Abstractions.Security;
using Sporim.Domain.Analytics;
using Sporim.Domain.Events;
using Sporim.Domain.Events.ValueObjects;
using Sporim.Domain.IdentityWallet;
using Sporim.Domain.IdentityWallet.Enums;
using Sporim.Domain.IdentityWallet.Repositories;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Primitives.Ids;
using Sporim.Infrastructure.Options;
using Sporim.Infrastructure.Persistence;
using Sporim.Infrastructure.Persistence.Entities;
using Sporim.Infrastructure.Services;
using Xunit;
using DomainEventCategory = Sporim.Domain.Events.Enums.EventCategory;
using DomainEventId = Sporim.Domain.Primitives.Ids.EventId;
using DomainEventStatus = Sporim.Domain.Events.Enums.EventStatus;

namespace Sporim.Api.Tests.Integration;

public sealed class ProofsProfileAndWorkersIntegrationTests(PostgresApiFactory factory)
    : IClassFixture<PostgresApiFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    [Fact]
    public async Task HealthEndpoint_ReturnsHealthyWithConnectedDatabase()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("healthy", payload.RootElement.GetProperty("status").GetString());
        Assert.Equal("connected", payload.RootElement.GetProperty("database").GetString());
    }

    [Fact]
    public async Task ProofsProfilePatchPublicProfileAndLeaderboard_WorkEndToEnd()
    {
        var moderatorToken = await CreateUserAndIssueTokenAsync("mod_proof_profile", UserRole.Moderator);
        using var modClient = factory.CreateClient();
        modClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", moderatorToken);

        // 1. Create and publish a Macro event
        var now = DateTimeOffset.UtcNow;
        var createEventResp = await modClient.PostAsJsonAsync("/api/v1/admin/events", new DraftEventRequest(
            Title: "Сохранит ли ЦБ ключевую ставку на ближайшем заседании?",
            Slug: $"cb-rate-{Guid.NewGuid():N}",
            Category: EventCategory.Macro,
            Description: "Решение совета директоров ЦБ по ключевой ставке.",
            ResolutionRules: "По официальному пресс-релизу на сайте cbr.ru.",
            EventDate: now.AddDays(5),
            AcceptUntil: now.AddDays(4),
            Outcomes:
            [
                new DraftOutcomeInput("YES", "Да — сохранит", 1),
                new DraftOutcomeInput("NO", "Нет — изменит", 2)
            ]));
        Assert.Equal(HttpStatusCode.Created, createEventResp.StatusCode);
        var draft = await createEventResp.Content.ReadFromJsonAsync<EventDetailsDto>(JsonOptions);
        Assert.NotNull(draft);

        var publishResp = await modClient.PatchAsJsonAsync(
            $"/api/v1/admin/events/{draft.Id}",
            new PatchDraftEventRequest(Status: EventStatus.Open));
        Assert.Equal(HttpStatusCode.OK, publishResp.StatusCode);
        var openEvent = await publishResp.Content.ReadFromJsonAsync<EventDetailsDto>(JsonOptions);
        Assert.NotNull(openEvent);
        var yesOutcome = openEvent.Outcomes.First(o => o.Code == "YES");

        // 2. Register an OAuth player
        using var playerClient = factory.CreateClient();
        var oauthTokenKey = $"tg:proof_player_{Guid.NewGuid():N}";
        var loginResp = await playerClient.PostAsJsonAsync(
            "/api/v1/auth/oauth/telegram",
            new OAuthLoginRequest(oauthTokenKey));
        Assert.Equal(HttpStatusCode.OK, loginResp.StatusCode);
        var login = await loginResp.Content.ReadFromJsonAsync<OAuthLoginResponse>(JsonOptions);
        Assert.NotNull(login);
        playerClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);

        // 3. PATCH /api/v1/me requires auth
        using var anonClient = factory.CreateClient();
        var unauthPatch = await anonClient.PatchAsJsonAsync(
            "/api/v1/me",
            new UpdateMyProfileRequest(DisplayName: "Неавторизованный"));
        Assert.Equal(HttpStatusCode.Unauthorized, unauthPatch.StatusCode);

        // 4. PATCH /api/v1/me updates displayName, email, notificationsEnabled
        var uniqueEmail = $"analyst_{Guid.NewGuid():N}@sporim.ru";
        var patchResp = await playerClient.PatchAsJsonAsync(
            "/api/v1/me",
            new UpdateMyProfileRequest(
                DisplayName: "Макро Аналитик",
                Email: uniqueEmail,
                NotificationsEnabled: false));
        Assert.Equal(HttpStatusCode.OK, patchResp.StatusCode);
        var patched = await patchResp.Content.ReadFromJsonAsync<UserProfileDto>(JsonOptions);
        Assert.NotNull(patched);
        Assert.Equal("Макро Аналитик", patched.DisplayName);
        Assert.Equal(uniqueEmail, patched.Email);
        Assert.False(patched.NotificationsEnabled);

        // GET /api/v1/me returns updated private fields
        var me = await playerClient.GetFromJsonAsync<UserProfileDto>("/api/v1/me", JsonOptions);
        Assert.NotNull(me);
        Assert.Equal("Макро Аналитик", me.DisplayName);
        Assert.Equal(uniqueEmail, me.Email);
        Assert.False(me.NotificationsEnabled);

        // 5. Public profile /api/v1/users/{username} NEVER leaks email or notificationsEnabled
        var publicRawResp = await anonClient.GetAsync($"/api/v1/users/{login.User.Username}");
        Assert.Equal(HttpStatusCode.OK, publicRawResp.StatusCode);
        var publicJsonText = await publicRawResp.Content.ReadAsStringAsync();
        using (var doc = JsonDocument.Parse(publicJsonText))
        {
            Assert.False(doc.RootElement.TryGetProperty("email", out _));
            Assert.False(doc.RootElement.TryGetProperty("notificationsEnabled", out _));
            Assert.Equal("Макро Аналитик", doc.RootElement.GetProperty("displayName").GetString());
        }

        var missingUserResp = await anonClient.GetAsync($"/api/v1/users/nonexistent_{Guid.NewGuid():N}");
        Assert.Equal(HttpStatusCode.NotFound, missingUserResp.StatusCode);
        var missingUserErr = await missingUserResp.Content.ReadFromJsonAsync<ApiError>(JsonOptions);
        Assert.Equal(ErrorCode.UserNotFound, missingUserErr!.Code);

        // 6. OAuth user can clear email with ""
        var clearEmailResp = await playerClient.PatchAsJsonAsync(
            "/api/v1/me",
            new UpdateMyProfileRequest(Email: ""));
        Assert.Equal(HttpStatusCode.OK, clearEmailResp.StatusCode);
        var cleared = await clearEmailResp.Content.ReadFromJsonAsync<UserProfileDto>(JsonOptions);
        Assert.Null(cleared!.Email);

        // 7. Place prediction and fetch public proof /api/v1/proofs/{shortCode}
        using var betReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/events/{openEvent.Id}/predictions")
        {
            Content = JsonContent.Create(new CreatePredictionRequest(
                OutcomeId: yesOutcome.Id,
                Stake: 150,
                Thesis: "Инфляция замедляется, ставка останется прежней.",
                EstimatedProbability: 75))
        };
        betReq.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
        var betResp = await playerClient.SendAsync(betReq);
        Assert.Equal(HttpStatusCode.Created, betResp.StatusCode);
        var placed = await betResp.Content.ReadFromJsonAsync<CreatePredictionResponse>(JsonOptions);
        Assert.NotNull(placed);

        var proofResp = await anonClient.GetAsync($"/api/v1/proofs/{placed.Prediction.ShortCode}");
        Assert.Equal(HttpStatusCode.OK, proofResp.StatusCode);
        var proof = await proofResp.Content.ReadFromJsonAsync<PublicProofDto>(JsonOptions);
        Assert.NotNull(proof);
        Assert.Equal(placed.Prediction.ShortCode, proof.ShortCode);
        Assert.Equal(login.User.Username, proof.Author.Username);
        Assert.Equal(openEvent.Id, proof.Event.Id);
        Assert.Equal(150, proof.StakeAmount);
        Assert.Null(proof.IsWin);

        var missingProofResp = await anonClient.GetAsync("/api/v1/proofs/ZZZZZZZZ");
        Assert.Equal(HttpStatusCode.NotFound, missingProofResp.StatusCode);
        var missingProofErr = await missingProofResp.Content.ReadFromJsonAsync<ApiError>(JsonOptions);
        Assert.Equal(ErrorCode.ProofNotFound, missingProofErr!.Code);

        // 8. Resolve event -> proof reflects win & resolution, leaderboard & portfolioMode reflect macro win
        var resolveResp = await modClient.PostAsJsonAsync(
            $"/api/v1/admin/events/{openEvent.Id}/resolve",
            new ResolveEventRequest(yesOutcome.Id, "Ставка сохранена.", "https://cbr.ru"));
        Assert.Equal(HttpStatusCode.OK, resolveResp.StatusCode);

        var resolvedProof = await anonClient.GetFromJsonAsync<PublicProofDto>(
            $"/api/v1/proofs/{placed.Prediction.ShortCode}",
            JsonOptions);
        Assert.NotNull(resolvedProof);
        Assert.True(resolvedProof.IsWin);
        Assert.NotNull(resolvedProof.Resolution);

        var portfolioProfile = await anonClient.GetFromJsonAsync<UserProfileDto>(
            $"/api/v1/users/{login.User.Username}?portfolioMode=true",
            JsonOptions);
        Assert.NotNull(portfolioProfile);
        Assert.Equal(1, portfolioProfile.Stats.ResolvedPredictions);
        Assert.Equal(1, portfolioProfile.Stats.WinsCount);
        Assert.Equal(100.0, portfolioProfile.Stats.WinRate);

        var leaderboard = await anonClient.GetFromJsonAsync<List<LeaderboardItemDto>>(
            "/api/v1/leaderboard?category=macro&limit=20",
            JsonOptions);
        Assert.NotNull(leaderboard);
        Assert.Contains(leaderboard, item =>
            item.Username == login.User.Username && item.WinsCount >= 1 && item.TotalResolved >= 1);

        var invalidLeaderboardResp = await anonClient.GetAsync("/api/v1/leaderboard?category=unknown");
        Assert.Equal(HttpStatusCode.BadRequest, invalidLeaderboardResp.StatusCode);
    }

    [Fact]
    public async Task BackgroundProcessorsAndBootstrapAdmin_CloseExpiredEventsProcessOutboxAndSeedAdmin()
    {
        using var scope = factory.Services.CreateScope();
        var sp = scope.ServiceProvider;
        var dbContext = sp.GetRequiredService<SporimDbContext>();
        var closer = sp.GetRequiredService<IEventAcceptanceCloser>();
        var outboxProcessor = sp.GetRequiredService<IOutboxProcessor>();

        // 1. Seed a bootstrap admin idempotently
        var adminEmail = $"bootstrap_{Guid.NewGuid():N}@sporim.ru";
        var adminUsername = $"admin_{Guid.NewGuid():N}"[..20];
        var bootstrapOptions = new BootstrapAdminOptions
        {
            Enabled = true,
            Email = adminEmail,
            Username = adminUsername,
            DisplayName = "Bootstrap Admin"
        };

        await DatabaseStartupInitializer.EnsureBootstrapAdminAsync(factory.Services, bootstrapOptions);
        await DatabaseStartupInitializer.EnsureBootstrapAdminAsync(factory.Services, bootstrapOptions);

        var createdAdmins = await dbContext.Users
            .AsNoTracking()
            .Where(u => u.Email == adminEmail)
            .ToListAsync();
        var admin = Assert.Single(createdAdmins);
        Assert.Equal(UserRole.Admin, admin.Role);

        // 2. Insert an Open event whose AcceptUntilUtc is already in the past
        var expiredEventId = Guid.NewGuid();
        var past = DateTimeOffset.UtcNow.AddMinutes(-10);
        dbContext.Events.Add(new EventEntity
        {
            Id = expiredEventId,
            Slug = $"expired-worker-{Guid.NewGuid():N}",
            CreatorId = admin.Id,
            Category = DomainEventCategory.Esports,
            Title = "Событие с истёкшим дедлайном приёма прогнозов",
            Description = "Проверка фонового закрытия приёма.",
            ResolutionRules = "Официальный протокол.",
            Status = DomainEventStatus.Open,
            EventDateUtc = DateTimeOffset.UtcNow.AddHours(2),
            AcceptUntilUtc = past,
            CreatedAtUtc = past.AddDays(-1),
            Outcomes =
            [
                new EventOutcomeEntity { Id = Guid.NewGuid(), EventId = expiredEventId, Code = "YES", Title = "Да", SortOrder = 1 },
                new EventOutcomeEntity { Id = Guid.NewGuid(), EventId = expiredEventId, Code = "NO", Title = "Нет", SortOrder = 2 }
            ]
        });
        await dbContext.SaveChangesAsync();

        // 3. Run EventAcceptanceCloser -> status becomes AwaitingResult and outbox event is enqueued
        var closedCount = await closer.CloseExpiredEventsAsync();
        Assert.True(closedCount >= 1);

        var updatedEvent = await dbContext.Events.AsNoTracking().FirstAsync(e => e.Id == expiredEventId);
        Assert.Equal(DomainEventStatus.AwaitingResult, updatedEvent.Status);

        // 4. Add a malformed outbox message and verify OutboxProcessor marks valid ones processed & fails bad one
        var poisonMessageId = Guid.NewGuid();
        dbContext.OutboxMessages.Add(new OutboxMessageEntity
        {
            Id = poisonMessageId,
            Type = "Sporim.Domain.UnknownEvent",
            PayloadJson = "{}",
            OccurredAtUtc = DateTimeOffset.UtcNow,
            Attempts = 0
        });
        await dbContext.SaveChangesAsync();

        var processedCount = await outboxProcessor.ProcessPendingBatchAsync();
        Assert.True(processedCount >= 1);

        var poisonRow = await dbContext.OutboxMessages.AsNoTracking().FirstAsync(m => m.Id == poisonMessageId);
        Assert.Null(poisonRow.ProcessedAtUtc);
        Assert.Equal(1, poisonRow.Attempts);
        Assert.False(string.IsNullOrWhiteSpace(poisonRow.LastError));

        var validUnprocessed = await dbContext.OutboxMessages
            .AsNoTracking()
            .CountAsync(m => m.ProcessedAtUtc == null && m.Id != poisonMessageId);
        Assert.Equal(0, validUnprocessed);
    }

    private async Task<string> CreateUserAndIssueTokenAsync(string usernamePrefix, UserRole role)
    {
        using var scope = factory.Services.CreateScope();
        var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var walletRepository = scope.ServiceProvider.GetRequiredService<IWalletRepository>();
        var userStatsRepository = scope.ServiceProvider.GetRequiredService<IUserStatsRepository>();
        var dbContext = scope.ServiceProvider.GetRequiredService<SporimDbContext>();
        var tokenService = scope.ServiceProvider.GetRequiredService<IAuthTokenService>();

        var now = DateTimeOffset.UtcNow;
        var userId = UserId.New();
        var uniqueUsername = $"{usernamePrefix}_{Guid.NewGuid():N}"[..24];

        var user = User.RegisterWithEmail(
            id: userId,
            username: Username.Create(uniqueUsername).Value,
            displayName: DisplayName.Create("Тестовый Модератор").Value,
            email: EmailAddress.Create($"{uniqueUsername}@sporim.ru").Value,
            utcNow: now,
            role: role).Value;

        await userRepository.AddAsync(user);
        await walletRepository.AddAsync(Wallet.CreateWithWelcomeBonus(userId, now).Value);
        await userStatsRepository.AddAsync(UserStats.CreateInitial(userId, now).Value);
        await dbContext.SaveChangesAsync();

        return tokenService.IssueAccessToken(user);
    }
}
