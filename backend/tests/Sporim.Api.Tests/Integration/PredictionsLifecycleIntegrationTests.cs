using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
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

public sealed class PredictionsLifecycleIntegrationTests(PostgresApiFactory factory)
    : IClassFixture<PostgresApiFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    [Fact]
    public async Task PredictionsAndWalletEndpoints_RequireAuthentication()
    {
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/predictions/my")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/wallet")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PostAsJsonAsync($"/api/v1/events/{Guid.NewGuid()}/predictions",
                new CreatePredictionRequest(Guid.NewGuid(), 100))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PostAsync($"/api/v1/predictions/{Guid.NewGuid()}/cancel", null)).StatusCode);
    }

    [Fact]
    public async Task FullPredictionLifecycle_PlaceReplayCancelResolvePayoutAndStats_WorksEndToEnd()
    {
        var moderatorToken = await CreateModeratorAndIssueTokenAsync("mod_pred_lifecycle");
        using var modClient = factory.CreateClient();
        modClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", moderatorToken);

        // 1. Moderator creates and publishes an event
        var now = DateTimeOffset.UtcNow;
        var createEventResp = await modClient.PostAsJsonAsync("/api/v1/admin/events", new DraftEventRequest(
            Title: "Выиграет ли NAVI следующий LAN?",
            Slug: $"navi-lan-{Guid.NewGuid():N}",
            Category: EventCategory.Esports,
            Description: "Крупный турнир по CS2 с участием NAVI.",
            ResolutionRules: "Официальный протокол организатора.",
            EventDate: now.AddDays(5),
            AcceptUntil: now.AddDays(4),
            Outcomes:
            [
                new DraftOutcomeInput("YES", "Да — NAVI победит", 1),
                new DraftOutcomeInput("NO", "Нет — победит другой коллектив", 2)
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
        Assert.Equal(2.00m, yesOutcome.Coefficient);

        // 2. Player logs in via OAuth -> gets JWT and 1000 welcome bonus
        using var playerClient = factory.CreateClient();
        var loginResp = await playerClient.PostAsJsonAsync(
            "/api/v1/auth/oauth/telegram",
            new OAuthLoginRequest($"tg:player_{Guid.NewGuid():N}"));
        Assert.Equal(HttpStatusCode.OK, loginResp.StatusCode);
        var login = await loginResp.Content.ReadFromJsonAsync<OAuthLoginResponse>(JsonOptions);
        Assert.NotNull(login);
        playerClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);

        var initialWallet = await playerClient.GetFromJsonAsync<WalletSummaryDto>("/api/v1/wallet", JsonOptions);
        Assert.NotNull(initialWallet);
        Assert.Equal(1000, initialWallet.Balance);

        // 3. Place prediction with Idempotency-Key -> 201 Created
        var firstKey = Guid.NewGuid().ToString();
        using var placeRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/events/{openEvent.Id}/predictions")
        {
            Content = JsonContent.Create(new CreatePredictionRequest(
                OutcomeId: yesOutcome.Id,
                Stake: 200,
                Thesis: "NAVI отлично играют на LAN.",
                EstimatedProbability: 65,
                ExpectedCoefficient: 2.00m))
        };
        placeRequest.Headers.Add("Idempotency-Key", firstKey);

        var placeResp = await playerClient.SendAsync(placeRequest);
        Assert.Equal(HttpStatusCode.Created, placeResp.StatusCode);
        var placed = await placeResp.Content.ReadFromJsonAsync<CreatePredictionResponse>(JsonOptions);
        Assert.NotNull(placed);
        Assert.False(placed.IsDuplicateReplay);
        Assert.Equal(800, placed.UpdatedBalance);
        Assert.Equal(200, placed.Prediction.StakeAmount);
        Assert.Equal(2.00m, placed.Prediction.Coefficient);
        Assert.False(string.IsNullOrWhiteSpace(placed.Prediction.ShortCode));
        Assert.NotNull(placed.Prediction.CancellationQuote);
        Assert.Equal(50, placed.Prediction.CancellationQuote!.DeductionPercent);
        Assert.Equal(100, placed.Prediction.CancellationQuote.RefundAmount);

        // 4. Replay with same Idempotency-Key -> 200 OK, no double debit
        using var replayRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/events/{openEvent.Id}/predictions")
        {
            Content = JsonContent.Create(new CreatePredictionRequest(
                OutcomeId: yesOutcome.Id,
                Stake: 200,
                ExpectedCoefficient: 2.00m))
        };
        replayRequest.Headers.Add("Idempotency-Key", firstKey);

        var replayResp = await playerClient.SendAsync(replayRequest);
        Assert.Equal(HttpStatusCode.OK, replayResp.StatusCode);
        var replayed = await replayResp.Content.ReadFromJsonAsync<CreatePredictionResponse>(JsonOptions);
        Assert.NotNull(replayed);
        Assert.True(replayed.IsDuplicateReplay);
        Assert.Equal(placed.Prediction.Id, replayed.Prediction.Id);
        Assert.Equal(800, replayed.UpdatedBalance);

        // 5. Event details and catalog reflect consensus, updated coefficient, and myPrediction
        var detailsAfterBet = await playerClient.GetFromJsonAsync<EventDetailsDto>(
            $"/api/v1/events/{openEvent.Id}",
            JsonOptions);
        Assert.NotNull(detailsAfterBet);
        Assert.Equal(1, detailsAfterBet.ParticipantsCount);
        Assert.NotNull(detailsAfterBet.MyPrediction);
        Assert.Equal(placed.Prediction.Id, detailsAfterBet.MyPrediction!.Id);
        Assert.Equal(1.00m, detailsAfterBet.Outcomes.First(o => o.Id == yesOutcome.Id).Coefficient);

        // 6. Stale expectedCoefficient -> 409 COEFFICIENT_CHANGED
        using var staleCoeffReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/events/{openEvent.Id}/predictions")
        {
            Content = JsonContent.Create(new CreatePredictionRequest(
                OutcomeId: yesOutcome.Id,
                Stake: 50,
                ExpectedCoefficient: 2.00m))
        };
        staleCoeffReq.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
        var staleCoeffResp = await playerClient.SendAsync(staleCoeffReq);
        Assert.Equal(HttpStatusCode.Conflict, staleCoeffResp.StatusCode);
        var staleCoeffError = await staleCoeffResp.Content.ReadFromJsonAsync<ApiError>(JsonOptions);
        Assert.Equal(ErrorCode.CoefficientChanged, staleCoeffError!.Code);

        // 7. Insufficient balance -> 409 INSUFFICIENT_BALANCE
        using var tooBigStakeReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/events/{openEvent.Id}/predictions")
        {
            Content = JsonContent.Create(new CreatePredictionRequest(
                OutcomeId: yesOutcome.Id,
                Stake: 5000,
                ExpectedCoefficient: 1.00m))
        };
        tooBigStakeReq.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
        var tooBigStakeResp = await playerClient.SendAsync(tooBigStakeReq);
        Assert.Equal(HttpStatusCode.Conflict, tooBigStakeResp.StatusCode);
        var tooBigError = await tooBigStakeResp.Content.ReadFromJsonAsync<ApiError>(JsonOptions);
        Assert.Equal(ErrorCode.InsufficientBalance, tooBigError!.Code);

        // 8. Cancel first prediction -> 200 OK with 100 pts refund (balance 800 -> 900)
        var cancelResp = await playerClient.PostAsync($"/api/v1/predictions/{placed.Prediction.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.OK, cancelResp.StatusCode);
        var canceled = await cancelResp.Content.ReadFromJsonAsync<CancelPredictionResponse>(JsonOptions);
        Assert.NotNull(canceled);
        Assert.NotNull(canceled.Prediction.CanceledAt);
        Assert.Equal(900, canceled.UpdatedBalance);

        // Replay cancel is idempotent (balance remains 900)
        var cancelReplayResp = await playerClient.PostAsync($"/api/v1/predictions/{placed.Prediction.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.OK, cancelReplayResp.StatusCode);
        var cancelReplayed = await cancelReplayResp.Content.ReadFromJsonAsync<CancelPredictionResponse>(JsonOptions);
        Assert.Equal(900, cancelReplayed!.UpdatedBalance);

        // 9. Place a second active prediction (now 0 active participants -> coeff back to 2.00)
        using var secondBetReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/events/{openEvent.Id}/predictions")
        {
            Content = JsonContent.Create(new CreatePredictionRequest(
                OutcomeId: yesOutcome.Id,
                Stake: 100,
                EstimatedProbability: 80,
                ExpectedCoefficient: 2.00m))
        };
        secondBetReq.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
        var secondBetResp = await playerClient.SendAsync(secondBetReq);
        Assert.Equal(HttpStatusCode.Created, secondBetResp.StatusCode);
        var secondBet = await secondBetResp.Content.ReadFromJsonAsync<CreatePredictionResponse>(JsonOptions);
        Assert.NotNull(secondBet);
        Assert.Equal(800, secondBet.UpdatedBalance);

        // 10. Moderator resolves event in favor of YES -> payout 100 * 2.00 = 200 (balance 800 -> 1000)
        var resolveResp = await modClient.PostAsJsonAsync(
            $"/api/v1/admin/events/{openEvent.Id}/resolve",
            new ResolveEventRequest(
                WinningOutcomeId: yesOutcome.Id,
                FactSummary: "NAVI выиграли финал 2:0.",
                SourceUrl: "https://www.hltv.org/results"));
        Assert.Equal(HttpStatusCode.OK, resolveResp.StatusCode);

        // 11. Verify /predictions/my, /wallet, and /me (with updated UserStats)
        var myPredictions = await playerClient.GetFromJsonAsync<List<MyPredictionItemDto>>(
            "/api/v1/predictions/my?category=esports",
            JsonOptions);
        Assert.NotNull(myPredictions);
        Assert.Equal(2, myPredictions.Count);

        var settledItem = Assert.Single(myPredictions, item => item.Prediction.Id == secondBet.Prediction.Id);
        Assert.True(settledItem.Prediction.IsWin);
        Assert.Equal(200, settledItem.Prediction.PayoutAmount);

        var canceledItem = Assert.Single(myPredictions, item => item.Prediction.Id == placed.Prediction.Id);
        Assert.NotNull(canceledItem.Prediction.CanceledAt);
        Assert.Null(canceledItem.Prediction.IsWin);

        var finalWallet = await playerClient.GetFromJsonAsync<WalletSummaryDto>("/api/v1/wallet", JsonOptions);
        Assert.NotNull(finalWallet);
        Assert.Equal(1000, finalWallet.Balance);
        Assert.Contains(finalWallet.Transactions, t => t.Reason == Contracts.LedgerReason.PredictionStake && t.AmountDelta == -200);
        Assert.Contains(finalWallet.Transactions, t => t.Reason == Contracts.LedgerReason.Refund && t.AmountDelta == 100);
        Assert.Contains(finalWallet.Transactions, t => t.Reason == Contracts.LedgerReason.PredictionPayout && t.AmountDelta == 200);

        var profile = await playerClient.GetFromJsonAsync<UserProfileDto>("/api/v1/me", JsonOptions);
        Assert.NotNull(profile);
        Assert.Equal(1000, profile.Balance);
        Assert.Equal(2, profile.Stats.TotalPredictions);
        Assert.Equal(1, profile.Stats.ResolvedPredictions);
        Assert.Equal(1, profile.Stats.WinsCount);
        Assert.Equal(100.0, profile.Stats.WinRate);

        // 12. Canceling a settled prediction or betting on a resolved event -> 409
        var cancelSettledResp = await playerClient.PostAsync($"/api/v1/predictions/{secondBet.Prediction.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.Conflict, cancelSettledResp.StatusCode);
        var cancelSettledErr = await cancelSettledResp.Content.ReadFromJsonAsync<ApiError>(JsonOptions);
        Assert.Equal(ErrorCode.PredictionNotCancelable, cancelSettledErr!.Code);

        using var closedBetReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/events/{openEvent.Id}/predictions")
        {
            Content = JsonContent.Create(new CreatePredictionRequest(yesOutcome.Id, 50))
        };
        closedBetReq.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
        var closedBetResp = await playerClient.SendAsync(closedBetReq);
        Assert.Equal(HttpStatusCode.Conflict, closedBetResp.StatusCode);
        var closedBetErr = await closedBetResp.Content.ReadFromJsonAsync<ApiError>(JsonOptions);
        Assert.Equal(ErrorCode.EventClosed, closedBetErr!.Code);
    }

    private async Task<string> CreateModeratorAndIssueTokenAsync(string username)
    {
        using var scope = factory.Services.CreateScope();
        var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var walletRepository = scope.ServiceProvider.GetRequiredService<IWalletRepository>();
        var userStatsRepository = scope.ServiceProvider.GetRequiredService<IUserStatsRepository>();
        var dbContext = scope.ServiceProvider.GetRequiredService<SporimDbContext>();
        var tokenService = scope.ServiceProvider.GetRequiredService<IAuthTokenService>();

        var now = DateTimeOffset.UtcNow;
        var userId = UserId.New();

        var user = User.RegisterWithEmail(
            id: userId,
            username: Username.Create(username).Value,
            displayName: DisplayName.Create("Модератор Тест").Value,
            email: EmailAddress.Create($"{username}@sporim.ru").Value,
            utcNow: now,
            role: UserRole.Moderator).Value;

        var wallet = Wallet.CreateWithWelcomeBonus(userId, now).Value;
        var stats = UserStats.CreateInitial(userId, now).Value;

        await userRepository.AddAsync(user);
        await walletRepository.AddAsync(wallet);
        await userStatsRepository.AddAsync(stats);
        await dbContext.SaveChangesAsync();

        return tokenService.IssueAccessToken(user);
    }
}
