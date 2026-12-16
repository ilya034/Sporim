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
using Sporim.Domain.IdentityWallet;
using Sporim.Domain.IdentityWallet.Enums;
using Sporim.Domain.IdentityWallet.Repositories;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Primitives.Ids;
using Sporim.Infrastructure.Persistence;
using Xunit;

namespace Sporim.Api.Tests.Integration;

public sealed class EventLifecycleIntegrationTests(PostgresApiFactory factory)
    : IClassFixture<PostgresApiFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    [Fact]
    public async Task AdminEndpoints_EnforceAuthenticationAndModeratorRole()
    {
        using var client = factory.CreateClient();

        // Guest -> 401
        var guestResponse = await client.GetAsync("/api/v1/admin/events");
        Assert.Equal(HttpStatusCode.Unauthorized, guestResponse.StatusCode);

        // Regular user -> 403
        var loginResp = await client.PostAsJsonAsync(
            "/api/v1/auth/oauth/telegram",
            new OAuthLoginRequest("tg:regular_player_lifecycle"));
        var login = await loginResp.Content.ReadFromJsonAsync<OAuthLoginResponse>(JsonOptions);
        Assert.NotNull(login);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);
        var forbiddenResp = await client.GetAsync("/api/v1/admin/events");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenResp.StatusCode);
        var forbiddenError = await forbiddenResp.Content.ReadFromJsonAsync<ApiError>(JsonOptions);
        Assert.NotNull(forbiddenError);
        Assert.Equal(ErrorCode.Forbidden, forbiddenError.Code);
    }

    [Fact]
    public async Task FullEventLifecycle_DraftUpdatePublishCatalogAndResolve_WorksEndToEnd()
    {
        var moderatorToken = await CreateModeratorAndIssueTokenAsync("mod_lifecycle");
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", moderatorToken);

        var now = DateTimeOffset.UtcNow;

        // 1. Create draft
        var createRequest = new DraftEventRequest(
            Title: "Выиграет ли Team Spirit следующий турнир?",
            Slug: "team-spirit-next-tournament",
            Category: EventCategory.Esports,
            Description: "Финальный турнир сезона по CS2 с участием топ-8 команд мира.",
            ResolutionRules: "Победа фиксируется по официальному протоколу организатора.",
            EventDate: now.AddDays(5),
            AcceptUntil: now.AddDays(4),
            Outcomes:
            [
                new DraftOutcomeInput("YES", "Да — Team Spirit победит", 1),
                new DraftOutcomeInput("NO", "Нет — победит другая команда", 2)
            ]);

        var createResponse = await client.PostAsJsonAsync("/api/v1/admin/events", createRequest);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<EventDetailsDto>(JsonOptions);
        Assert.NotNull(created);
        Assert.Equal(EventStatus.Draft, created.Status);
        Assert.Equal(2, created.Outcomes.Count);

        // 2. Draft is visible in admin list, NOT in public catalog
        var adminDraftsResp = await client.GetAsync("/api/v1/admin/events?status=draft");
        Assert.Equal(HttpStatusCode.OK, adminDraftsResp.StatusCode);
        var adminDrafts = await adminDraftsResp.Content.ReadFromJsonAsync<List<EventDetailsDto>>(JsonOptions);
        Assert.NotNull(adminDrafts);
        Assert.Contains(adminDrafts, e => e.Id == created.Id);

        using var publicClient = factory.CreateClient();
        var publicBeforePublish = await publicClient.GetFromJsonAsync<EventCatalogResponse>(
            "/api/v1/events?search=Spirit",
            JsonOptions);
        Assert.NotNull(publicBeforePublish);
        Assert.DoesNotContain(publicBeforePublish.Items, e => e.Id == created.Id);

        // 3. Patch draft title
        var patchTitleResp = await client.PatchAsJsonAsync(
            $"/api/v1/admin/events/{created.Id}",
            new PatchDraftEventRequest(Title: "Выиграет ли Team Spirit гранд-финал?"));
        Assert.Equal(HttpStatusCode.OK, patchTitleResp.StatusCode);
        var patched = await patchTitleResp.Content.ReadFromJsonAsync<EventDetailsDto>(JsonOptions);
        Assert.NotNull(patched);
        Assert.Equal("Выиграет ли Team Spirit гранд-финал?", patched.Title);
        Assert.Equal(EventStatus.Draft, patched.Status);

        // 4. Publish event
        var publishResp = await client.PatchAsJsonAsync(
            $"/api/v1/admin/events/{created.Id}",
            new PatchDraftEventRequest(Status: EventStatus.Open));
        Assert.Equal(HttpStatusCode.OK, publishResp.StatusCode);
        var published = await publishResp.Content.ReadFromJsonAsync<EventDetailsDto>(JsonOptions);
        Assert.NotNull(published);
        Assert.Equal(EventStatus.Open, published.Status);

        // 5. Public catalog & details now return the published event
        var publicAfterPublish = await publicClient.GetFromJsonAsync<EventCatalogResponse>(
            "/api/v1/events?category=esports&onlyActive=true&search=Spirit",
            JsonOptions);
        Assert.NotNull(publicAfterPublish);
        Assert.Contains(publicAfterPublish.Items, e => e.Id == created.Id);

        var detailsResp = await publicClient.GetAsync($"/api/v1/events/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, detailsResp.StatusCode);
        var details = await detailsResp.Content.ReadFromJsonAsync<EventDetailsDto>(JsonOptions);
        Assert.NotNull(details);
        Assert.Equal(EventStatus.Open, details.Status);

        // 6. Deleting an open event is rejected with 409 INVALID_DRAFT_STATE
        var deletePublishedResp = await client.DeleteAsync($"/api/v1/admin/events/{created.Id}");
        Assert.Equal(HttpStatusCode.Conflict, deletePublishedResp.StatusCode);
        var deleteError = await deletePublishedResp.Content.ReadFromJsonAsync<ApiError>(JsonOptions);
        Assert.NotNull(deleteError);
        Assert.Equal(ErrorCode.InvalidDraftState, deleteError.Code);

        // 7. Resolve event
        var winningOutcomeId = published.Outcomes.First(o => o.Code == "YES").Id;
        var resolveResp = await client.PostAsJsonAsync(
            $"/api/v1/admin/events/{created.Id}/resolve",
            new ResolveEventRequest(
                WinningOutcomeId: winningOutcomeId,
                FactSummary: "Team Spirit одержала победу в гранд-финале со счётом 3:1.",
                SourceUrl: "https://www.hltv.org/results"));

        Assert.Equal(HttpStatusCode.OK, resolveResp.StatusCode);
        var resolved = await resolveResp.Content.ReadFromJsonAsync<EventDetailsDto>(JsonOptions);
        Assert.NotNull(resolved);
        Assert.Equal(EventStatus.Resolved, resolved.Status);
        Assert.NotNull(resolved.Resolution);
        Assert.Equal(winningOutcomeId, resolved.Resolution.WinningOutcomeId);

        // Verify resolution and audit logs persisted in PostgreSQL
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SporimDbContext>();
        var dbResolution = await db.Resolutions.AsNoTracking().FirstOrDefaultAsync(r => r.EventId == created.Id);
        var auditCount = await db.AuditLogs.AsNoTracking().CountAsync(a => a.TargetId == created.Id);

        Assert.NotNull(dbResolution);
        Assert.True(auditCount >= 4); // created + updated + published + resolved
    }

    [Fact]
    public async Task DeleteDraftEvent_RemovesDraftFromPostgres()
    {
        var moderatorToken = await CreateModeratorAndIssueTokenAsync("mod_delete_draft");
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", moderatorToken);

        var now = DateTimeOffset.UtcNow;
        var createResponse = await client.PostAsJsonAsync(
            "/api/v1/admin/events",
            new DraftEventRequest(
                Title: "Временный черновик на удаление",
                Slug: null,
                Category: EventCategory.StudentUgc,
                Description: "Описание временного черновика для проверки удаления.",
                ResolutionRules: "Правила проверки удаления черновика.",
                EventDate: now.AddDays(7),
                AcceptUntil: now.AddDays(6),
                Outcomes:
                [
                    new DraftOutcomeInput("YES", "Да", 1),
                    new DraftOutcomeInput("NO", "Нет", 2)
                ]));

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<EventDetailsDto>(JsonOptions);
        Assert.NotNull(created);

        var deleteResp = await client.DeleteAsync($"/api/v1/admin/events/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResp.StatusCode);

        var getResp = await client.GetAsync($"/api/v1/events/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getResp.StatusCode);
    }

    private async Task<string> CreateModeratorAndIssueTokenAsync(string usernameRaw)
    {
        using var scope = factory.Services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<SporimDbContext>();
        var userRepo = sp.GetRequiredService<IUserRepository>();
        var walletRepo = sp.GetRequiredService<IWalletRepository>();
        var statsRepo = sp.GetRequiredService<IUserStatsRepository>();
        var tokenService = sp.GetRequiredService<IAuthTokenService>();

        var now = DateTimeOffset.UtcNow;
        var userId = UserId.New();
        var user = User.RegisterWithEmail(
            id: userId,
            username: Username.Create(usernameRaw).Value,
            displayName: DisplayName.Create("Модератор Тест").Value,
            email: EmailAddress.Create($"{usernameRaw}@sporim.ru").Value,
            utcNow: now,
            role: UserRole.Moderator).Value;

        await userRepo.AddAsync(user);
        await walletRepo.AddAsync(Wallet.CreateWithWelcomeBonus(userId, now).Value);
        await statsRepo.AddAsync(UserStats.CreateInitial(userId, now).Value);
        await db.SaveChangesAsync();

        return tokenService.IssueAccessToken(user);
    }
}
