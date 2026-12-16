using Microsoft.EntityFrameworkCore;
using Sporim.Domain.Analytics;
using Sporim.Domain.Analytics.Policies;
using Sporim.Domain.Analytics.ValueObjects;
using Sporim.Domain.Events;
using Sporim.Domain.Events.Enums;
using Sporim.Domain.Events.ValueObjects;
using Sporim.Domain.IdentityWallet;
using Sporim.Domain.IdentityWallet.Enums;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Predictions;
using Sporim.Domain.Predictions.ValueObjects;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Resolution;
using Sporim.Domain.Resolution.ValueObjects;
using Sporim.Domain.Sharing;
using Sporim.Infrastructure.Persistence;
using Sporim.Infrastructure.Persistence.Converters;
using Sporim.Infrastructure.Persistence.DesignTime;
using Sporim.Infrastructure.Persistence.Mappers;
using Sporim.Infrastructure.Persistence.ReadRepositories;
using Xunit;

namespace Sporim.Infrastructure.Tests;

public sealed class DbContextSchemaAndMappersTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void DbContextModel_ContainsAllThirteenTablesAndValidPostgreSqlDdl()
    {
        using var dbContext = new SporimDbContextFactory().CreateDbContext([]);

        var tables = dbContext.Model
            .GetEntityTypes()
            .Select(et => et.GetTableName())
            .Where(name => name is not null)
            .ToHashSet(StringComparer.Ordinal);

        string[] expectedTables =
        [
            "users",
            "wallets",
            "ledger",
            "events",
            "event_outcomes",
            "favorite_events",
            "predictions",
            "resolutions",
            "prediction_settlements",
            "audit_logs",
            "user_stats",
            "proof_media_metadata",
            "outbox_messages"
        ];

        Assert.Equal(expectedTables.Length, tables.Count);
        foreach (var table in expectedTables)
        {
            Assert.Contains(table, tables);
        }

        var ddl = dbContext.Database.GenerateCreateScript();
        Assert.Contains("chk_events_accept_until_lte_event_date", ddl);
        Assert.Contains("chk_wallets_balance_non_negative", ddl);
        Assert.Contains("ux_ledger_idempotency", ddl);
        Assert.Contains("ix_predictions_user_event", ddl);
        Assert.Contains("chk_predictions_coefficient_positive", ddl);
        Assert.Contains("canceled_at", ddl);
        Assert.Contains("ux_predictions_idempotency_key", ddl);
        Assert.Contains("ux_predictions_short_code", ddl);
        Assert.Contains("ix_outbox_messages_unprocessed", ddl);
        Assert.Contains("clock_timestamp()", ddl);
        Assert.DoesNotContain("xmin xid", ddl);
    }

    [Fact]
    public void SnakeCaseEnumConverter_MapsOpenApiEnumValuesCorrectly()
    {
        AssertEnumRoundTrip(UserRole.Moderator, "moderator");
        AssertEnumRoundTrip(AuthProvider.Telegram, "telegram");
        AssertEnumRoundTrip(LedgerReason.WelcomeBonus, "welcome_bonus");
        AssertEnumRoundTrip(LedgerReferenceType.Prediction, "prediction");
        AssertEnumRoundTrip(EventCategory.StudentUgc, "student_ugc");
        AssertEnumRoundTrip(EventStatus.AwaitingResult, "awaiting_result");
        AssertEnumRoundTrip(PlayerRank.Strategist, "strategist");
        AssertEnumRoundTrip(AuditAction.EventDraftCreated, "event_draft_created");
        AssertEnumRoundTrip(MediaRenderStatus.Ready, "ready");
    }

    [Fact]
    public void PersistenceMappers_RoundTripAggregatesWithoutRaisingDuplicateDomainEvents()
    {
        var userId = UserId.New();
        var user = User.RegisterWithEmail(
            userId,
            Username.Create("vanya_analyst").Value,
            DisplayName.Create("Ваня").Value,
            EmailAddress.Create("vanya@sporim.ru").Value,
            Now,
            UserRole.Moderator).Value;

        var rehydratedUser = UserMapper.ToDomain(UserMapper.ToEntity(user));
        Assert.Equal(user.Id, rehydratedUser.Id);
        Assert.Equal(user.Username, rehydratedUser.Username);
        Assert.Equal(user.Role, rehydratedUser.Role);
        Assert.Empty(rehydratedUser.DomainEvents);

        var wallet = Wallet.CreateWithWelcomeBonus(userId, Now).Value;
        var rehydratedWallet = WalletMapper.ToDomain(
            WalletMapper.ToEntity(wallet),
            wallet.RecordedEntries.Select(WalletMapper.ToEntity));
        Assert.Equal(wallet.Balance, rehydratedWallet.Balance);
        Assert.Empty(rehydratedWallet.RecordedEntries);
        Assert.True(rehydratedWallet.HasAppliedOperation(LedgerReason.WelcomeBonus, LedgerReference.ForSystem(userId)));

        var eventId = EventId.New();
        var predictionEvent = PredictionEvent.CreateDraft(
            eventId,
            EventSlug.Create("final-match-2026").Value,
            userId,
            EventCategory.Esports,
            EventTitle.Create("Победит ли команда А в финале турнира?").Value,
            "Финальный матч турнира.",
            "Победа по официальному протоколу.",
            EventSchedule.Create(Now.AddDays(2), Now.AddDays(1)).Value,
            [
                OutcomeDraft.Create(OutcomeCode.Create("YES").Value, "Да", 1).Value,
                OutcomeDraft.Create(OutcomeCode.Create("NO").Value, "Нет", 2).Value
            ],
            Now).Value;

        var rehydratedEvent = EventMapper.ToDomain(EventMapper.ToEntity(predictionEvent));
        Assert.Equal(predictionEvent.Id, rehydratedEvent.Id);
        Assert.Equal(2, rehydratedEvent.Outcomes.Count);
        Assert.Empty(rehydratedEvent.DomainEvents);

        var predictionId = PredictionId.New();
        var shortCode = ShortCode.Create("k9x2mP8q").Value;
        var prediction = Prediction.Create(
            predictionId,
            shortCode,
            userId,
            eventId,
            predictionEvent.Outcomes[0].Id,
            Points.FromTrusted(250),
            EstimatedProbability.Create(75).Value,
            ThesisText.CreateOptional("Сильнее драфты.").Value,
            IdempotencyKey.New(),
            Now,
            2.15m).Value;
        Assert.True(prediction.Cancel(Now.AddMinutes(5)).IsSuccess);

        var rehydratedPrediction = PredictionMapper.ToDomain(PredictionMapper.ToEntity(prediction));
        Assert.Equal(prediction.ShortCode, rehydratedPrediction.ShortCode);
        Assert.Equal(prediction.EstimatedProbability, rehydratedPrediction.EstimatedProbability);
        Assert.Equal(2.15m, rehydratedPrediction.Coefficient);
        Assert.Equal(Now.AddMinutes(5), rehydratedPrediction.CanceledAtUtc);
        Assert.True(rehydratedPrediction.IsCanceled);
        Assert.Empty(rehydratedPrediction.DomainEvents);

        var resolution = EventResolution.Create(
            eventId,
            predictionEvent.Outcomes[0].Id,
            FactSummary.Create("Команда А победила 3:1.").Value,
            ProofSourceUrl.CreateOptional("https://liquipedia.net/match").Value,
            userId,
            Now.AddDays(3)).Value;

        var rehydratedResolution = EventResolutionMapper.ToDomain(EventResolutionMapper.ToEntity(resolution));
        Assert.Equal(resolution.FactSummary, rehydratedResolution.FactSummary);
        Assert.Empty(rehydratedResolution.DomainEvents);

        var stats = UserStats.CreateInitial(userId, Now).Value;
        stats.Recalculate(
            1,
            [new SettledPredictionSample(predictionId, true, EstimatedProbability.Create(75).Value, Now.AddDays(3))],
            new DefaultRankPolicy(),
            Now.AddDays(3));

        var rehydratedStats = UserStatsMapper.ToDomain(UserStatsMapper.ToEntity(stats));
        Assert.Equal(stats.WinRate, rehydratedStats.WinRate);
        Assert.Equal(stats.BrierScore, rehydratedStats.BrierScore);
        Assert.Equal(stats.Streak, rehydratedStats.Streak);

        var proofMedia = ProofMediaMetadata.CreatePending(predictionId, shortCode).Value;
        proofMedia.MarkReady(new Uri("https://cdn.sporim.ru/og/k9x2mP8q.png"), Now.AddMinutes(1));
        var rehydratedMedia = ProofMediaMetadataMapper.ToDomain(ProofMediaMetadataMapper.ToEntity(proofMedia));
        Assert.Equal(MediaRenderStatus.Ready, rehydratedMedia.Status);
        Assert.Equal(proofMedia.OgImageUrl, rehydratedMedia.OgImageUrl);
    }

    [Fact]
    public void AggregateTracker_SyncsMutationsLedgerEntriesOutcomesAndOutboxMessages()
    {
        using var dbContext = new SporimDbContextFactory().CreateDbContext([]);

        var userId = UserId.New();
        var user = User.RegisterWithEmail(
            userId,
            Username.Create("tracker_user").Value,
            DisplayName.Create("Трекер").Value,
            EmailAddress.Create("tracker@sporim.ru").Value,
            Now).Value;
        var userEntity = UserMapper.ToEntity(user);
        dbContext.Users.Add(userEntity);
        dbContext.Tracker.TrackUser(user, userEntity);

        var wallet = Wallet.CreateWithWelcomeBonus(userId, Now).Value;
        var walletEntity = WalletMapper.ToEntity(wallet);
        dbContext.Wallets.Add(walletEntity);
        dbContext.Tracker.TrackWallet(wallet, walletEntity);

        var eventId = EventId.New();
        var predictionEvent = PredictionEvent.CreateDraft(
            eventId,
            EventSlug.Create("tracker-event").Value,
            userId,
            EventCategory.Macro,
            EventTitle.Create("Повысит ли ЦБ ключевую ставку на заседании?").Value,
            "Заседание совета директоров.",
            "По официальному пресс-релизу.",
            EventSchedule.Create(Now.AddDays(5), Now.AddDays(4)).Value,
            [
                OutcomeDraft.Create(OutcomeCode.Create("YES").Value, "Да", 1).Value,
                OutcomeDraft.Create(OutcomeCode.Create("NO").Value, "Нет", 2).Value
            ],
            Now).Value;
        var eventEntity = EventMapper.ToEntity(predictionEvent);
        dbContext.Events.Add(eventEntity);
        dbContext.Tracker.TrackEvent(predictionEvent, eventEntity);

        // Mutate tracked aggregates
        Assert.True(wallet.DebitForPrediction(Points.FromTrusted(150), PredictionId.New(), predictionEvent.Title.Value, Now.AddMinutes(5)).IsSuccess);
        Assert.True(predictionEvent.UpdateDraft(
            EventTitle.Create("Повысит ли ЦБ ключевую ставку в декабре?").Value,
            EventCategory.Macro,
            "Обновлённое описание.",
            "Обновлённые правила.",
            EventSchedule.Create(Now.AddDays(6), Now.AddDays(5)).Value,
            [
                OutcomeDraft.Create(OutcomeCode.Create("YES").Value, "Да, повысит", 1, predictionEvent.Outcomes[0].Id).Value,
                OutcomeDraft.Create(OutcomeCode.Create("HOLD").Value, "Оставит без изменений", 2).Value
            ]).IsSuccess);
        Assert.True(predictionEvent.Publish(Now.AddMinutes(10)).IsSuccess);

        // Synchronize into EF change tracker
        dbContext.Tracker.SyncChangesToDbContext(dbContext);

        Assert.Equal(850, walletEntity.Balance);
        Assert.Equal(2, dbContext.LedgerEntries.Local.Count);
        Assert.Equal(EventStatus.Open, eventEntity.Status);
        Assert.Equal(2, eventEntity.Outcomes.Count);
        Assert.Contains(eventEntity.Outcomes, o => o.Code == "YES" && o.Title == "Да, повысит");
        Assert.Contains(eventEntity.Outcomes, o => o.Code == "HOLD");
        Assert.DoesNotContain(eventEntity.Outcomes, o => o.Code == "NO");
        Assert.Equal(2, dbContext.OutboxMessages.Local.Count);

        // Idempotent re-sync should not duplicate ledger entries or outbox messages
        dbContext.Tracker.SyncChangesToDbContext(dbContext);
        Assert.Equal(2, dbContext.LedgerEntries.Local.Count);
        Assert.Equal(2, dbContext.OutboxMessages.Local.Count);

        dbContext.Tracker.ClearPendingArtifactsAfterSave();
        Assert.Empty(wallet.RecordedEntries);
        Assert.Empty(user.DomainEvents);
        Assert.Empty(predictionEvent.DomainEvents);
    }

    [Fact]
    public void AggregateTracker_UntrackEvent_PreventsRemovedAggregateEventsFromReachingOutbox()
    {
        using var dbContext = new SporimDbContextFactory().CreateDbContext([]);

        var creatorId = UserId.New();
        var eventId = EventId.New();
        var predictionEvent = PredictionEvent.CreateDraft(
            eventId,
            EventSlug.Create("removed-event").Value,
            creatorId,
            EventCategory.Macro,
            EventTitle.Create("Удалённое событие с доменным событием?").Value,
            "Описание события.",
            "Правила резолюции.",
            EventSchedule.Create(Now.AddDays(5), Now.AddDays(4)).Value,
            [
                OutcomeDraft.Create(OutcomeCode.Create("YES").Value, "Да", 1).Value,
                OutcomeDraft.Create(OutcomeCode.Create("NO").Value, "Нет", 2).Value
            ],
            Now).Value;

        var entity = EventMapper.ToEntity(predictionEvent);
        dbContext.Events.Add(entity);
        dbContext.Tracker.TrackEvent(predictionEvent, entity);
        Assert.True(predictionEvent.Publish(Now.AddMinutes(1)).IsSuccess);
        Assert.Single(predictionEvent.DomainEvents);

        var untracked = dbContext.Tracker.UntrackEvent(eventId);
        Assert.Same(entity, untracked);

        dbContext.Tracker.SyncChangesToDbContext(dbContext);
        Assert.Empty(dbContext.OutboxMessages.Local);
    }

    [Fact]
    public void EventReadQueryHelpers_EscapesLikeWildcardsAndComputesEffectiveStatus()
    {
        Assert.Equal(@"100\% \_test\\value", EventReadQueryHelpers.EscapeLikePattern(@"100% _test\value"));
        Assert.Equal("/p/k9x2mP8q", EventReadQueryHelpers.BuildProofUrl("k9x2mP8q"));
        Assert.Equal(
            EventStatus.Open,
            EventReadQueryHelpers.ComputeEffectiveStatus(EventStatus.Open, Now.AddMinutes(1), Now));
        Assert.Equal(
            EventStatus.AwaitingResult,
            EventReadQueryHelpers.ComputeEffectiveStatus(EventStatus.Open, Now, Now));
        Assert.Equal(
            EventStatus.Resolved,
            EventReadQueryHelpers.ComputeEffectiveStatus(EventStatus.Resolved, Now.AddHours(-1), Now));
    }

    private static void AssertEnumRoundTrip<TEnum>(TEnum value, string expectedSnakeCase)
        where TEnum : struct, Enum
    {
        var converter = new SnakeCaseEnumConverter<TEnum>();
        var toProvider = converter.ConvertToProviderExpression.Compile();
        var fromProvider = converter.ConvertFromProviderExpression.Compile();

        var serialized = toProvider(value);
        Assert.Equal(expectedSnakeCase, serialized);
        Assert.Equal(value, fromProvider(serialized));
    }
}
