using Sporim.Domain.Events;
using Sporim.Domain.Events.Enums;
using Sporim.Domain.Events.ValueObjects;
using Sporim.Domain.IdentityWallet;
using Sporim.Domain.IdentityWallet.Enums;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Predictions;
using Sporim.Domain.Predictions.ValueObjects;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;
using Sporim.Domain.Resolution;
using Sporim.Domain.Resolution.DomainEvents;
using Sporim.Domain.Resolution.Policies;
using Sporim.Domain.Resolution.Services;
using Sporim.Domain.Resolution.ValueObjects;
using Xunit;

namespace Sporim.Domain.Tests;

public sealed class ResolutionAndPayoutTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ParimutuelPoolPayoutPolicy_DistributesFullPoolWithZeroMarginAndLargestRemainder()
    {
        var eventId = EventId.New();
        var yesOutcome = OutcomeId.New();
        var noOutcome = OutcomeId.New();

        // Total pool = 10 + 10 + 10 + 70 = 100; winning pool = 30.
        // Base share per winner = floor(10 * 100 / 30) = 33, remainder = 10 each, leftover = 1.
        // Earliest prediction gets +1 -> 34, others get 33 and 33. Total = 100.
        var w1 = CreatePrediction(eventId, yesOutcome, 10, "a1b2c3d4", Now.AddMinutes(1));
        var w2 = CreatePrediction(eventId, yesOutcome, 10, "a1b2c3d5", Now.AddMinutes(2));
        var w3 = CreatePrediction(eventId, yesOutcome, 10, "a1b2c3d6", Now.AddMinutes(3));
        var loser = CreatePrediction(eventId, noOutcome, 70, "a1b2c3d7", Now.AddMinutes(4));
        var freeWinner = CreatePrediction(eventId, yesOutcome, 0, "a1b2c3d8", Now.AddMinutes(5));

        var policy = new ParimutuelPoolPayoutPolicy();
        var payouts = policy.CalculatePayouts([w3, loser, w1, freeWinner, w2], yesOutcome);

        Assert.Equal(34, payouts[w1.Id].Value);
        Assert.Equal(33, payouts[w2.Id].Value);
        Assert.Equal(33, payouts[w3.Id].Value);
        Assert.Equal(0, payouts[loser.Id].Value);
        Assert.Equal(0, payouts[freeWinner.Id].Value);
        Assert.Equal(100, payouts.Values.Sum(p => p.Value));
    }

    [Fact]
    public void ParimutuelPoolPayoutPolicy_HandlesProportionalSplitAllWinnersAndNoWinners()
    {
        var eventId = EventId.New();
        var yesOutcome = OutcomeId.New();
        var noOutcome = OutcomeId.New();
        var policy = new ParimutuelPoolPayoutPolicy();

        // Proportional split: winners stake 100 and 300 (winningPool=400), loser stakes 400 (totalPool=800) -> 200 and 600
        var p1 = CreatePrediction(eventId, yesOutcome, 100, "p1000001", Now);
        var p2 = CreatePrediction(eventId, yesOutcome, 300, "p1000002", Now.AddMinutes(1));
        var p3 = CreatePrediction(eventId, noOutcome, 400, "p1000003", Now.AddMinutes(2));
        var proportional = policy.CalculatePayouts([p1, p2, p3], yesOutcome);
        Assert.Equal(200, proportional[p1.Id].Value);
        Assert.Equal(600, proportional[p2.Id].Value);
        Assert.Equal(0, proportional[p3.Id].Value);

        // Everyone bet on winning outcome -> exact stake return
        var allWinners = policy.CalculatePayouts([p1, p2], yesOutcome);
        Assert.Equal(100, allWinners[p1.Id].Value);
        Assert.Equal(300, allWinners[p2.Id].Value);

        // Nobody bet points on winning outcome (W = 0, T = 400) -> stakes are returned in full so sum(P_i) == T
        var freeWinner = CreatePrediction(eventId, yesOutcome, 0, "p1000004", Now.AddMinutes(3));
        var noWinners = policy.CalculatePayouts([p3, freeWinner], yesOutcome);
        Assert.Equal(400, noWinners[p3.Id].Value);
        Assert.Equal(0, noWinners[freeWinner.Id].Value);
        Assert.Equal(400, noWinners.Values.Sum(p => p.Value));
    }

    [Fact]
    public void ParimutuelPoolPayoutPolicy_PreventsOverflowForVeryLargePools()
    {
        var eventId = EventId.New();
        var yesOutcome = OutcomeId.New();
        var noOutcome = OutcomeId.New();

        var hugeWin = CreatePrediction(eventId, yesOutcome, 1_000_000_000_000L, "h1000001", Now);
        var hugeLose = CreatePrediction(eventId, noOutcome, 2_000_000_000_000L, "h1000002", Now.AddSeconds(1));

        var payouts = new ParimutuelPoolPayoutPolicy().CalculatePayouts([hugeWin, hugeLose], yesOutcome);

        Assert.Equal(3_000_000_000_000L, payouts[hugeWin.Id].Value);
        Assert.Equal(0, payouts[hugeLose.Id].Value);
    }

    [Fact]
    public void FixedMultiplierPayoutPolicy_AppliesMultiplierWithAwayFromZeroRounding()
    {
        var eventId = EventId.New();
        var yesOutcome = OutcomeId.New();
        var noOutcome = OutcomeId.New();

        var winner = CreatePrediction(eventId, yesOutcome, 250, "f1000001", Now);
        var loser = CreatePrediction(eventId, noOutcome, 250, "f1000002", Now);

        var payouts = new FixedMultiplierPayoutPolicy().CalculatePayouts([winner, loser], yesOutcome);

        Assert.Equal(450, payouts[winner.Id].Value);
        Assert.Equal(0, payouts[loser.Id].Value);
    }

    [Fact]
    public void EventResolutionService_EnforcesModerationRightsAndSettlementIsIdempotent()
    {
        var ev = PredictionEvent.CreateDraft(
            EventId.New(),
            EventSlug.Create("cb-rate-decision").Value,
            UserId.New(),
            EventCategory.Macro,
            EventTitle.Create("Сохранит ли ЦБ РФ ключевую ставку без изменений?").Value,
            "Заседание Совета директоров",
            "По пресс-релизу ЦБ РФ",
            EventSchedule.Create(Now.AddDays(2), Now.AddDays(1)).Value,
            [
                OutcomeDraft.Create(OutcomeCode.Create("YES").Value, "Да", 1).Value,
                OutcomeDraft.Create(OutcomeCode.Create("NO").Value, "Нет", 2).Value
            ],
            Now).Value;
        Assert.True(ev.Publish(Now).IsSuccess);

        var regularUser = User.RegisterWithEmail(
            UserId.New(),
            Username.Create("regular_user").Value,
            DisplayName.Create("Игрок").Value,
            EmailAddress.Create("user@sporim.ru").Value,
            Now).Value;

        var moderator = User.RegisterWithEmail(
            UserId.New(),
            Username.Create("mod_max").Value,
            DisplayName.Create("Максим").Value,
            EmailAddress.Create("mod@sporim.ru").Value,
            Now,
            UserRole.Moderator).Value;

        var fact = FactSummary.Create("Банк России сохранил ключевую ставку на прежнем уровне.").Value;
        var sourceUrl = ProofSourceUrl.CreateOptional("https://cbr.ru/press/").Value;
        var resolutionService = new EventResolutionService();

        var forbidden =
            resolutionService.ResolveEvent(ev, regularUser, ev.Outcomes[0].Id, fact, sourceUrl, Now.AddDays(2));
        Assert.True(forbidden.IsFailure);
        Assert.Equal(DomainErrorCode.Forbidden, forbidden.Error?.Code);

        var resolved =
            resolutionService.ResolveEvent(ev, moderator, ev.Outcomes[0].Id, fact, sourceUrl, Now.AddDays(2));
        Assert.True(resolved.IsSuccess);
        Assert.Equal(EventStatus.Resolved, ev.Status);
        Assert.Equal(AuditAction.EventResolved, resolved.Value.AuditLog.Action);
        Assert.Contains(resolved.Value.Resolution.DomainEvents, e => e is EventResolvedDomainEvent);

        var secondResolve = resolutionService.ResolveEvent(ev, moderator, ev.Outcomes[0].Id, fact, sourceUrl,
            Now.AddDays(2).AddMinutes(1));
        Assert.True(secondResolve.IsFailure);
        Assert.Equal(DomainErrorCode.InvalidDraftState, secondResolve.Error?.Code);

        var winPred = CreatePrediction(ev.Id, ev.Outcomes[0].Id, 200, "s1000001", Now.AddHours(1));
        var losePred = CreatePrediction(ev.Id, ev.Outcomes[1].Id, 300, "s1000002", Now.AddHours(2));

        var settlementService = new EventSettlementService();
        var settlements = settlementService.SettleEvent(
            resolved.Value.Resolution,
            [winPred, losePred],
            new ParimutuelPoolPayoutPolicy(),
            Now.AddDays(2).AddMinutes(5),
            new HashSet<PredictionId> { losePred.Id });

        Assert.True(settlements.IsSuccess);
        var onlyNew = Assert.Single(settlements.Value);
        Assert.Equal(winPred.Id, onlyNew.PredictionId);
        Assert.True(onlyNew.IsWin);
        Assert.Equal(500, onlyNew.PayoutAmount.Value);

        var duplicateSettlement = settlementService.SettleEvent(
            resolved.Value.Resolution,
            [winPred, winPred],
            new ParimutuelPoolPayoutPolicy(),
            Now.AddDays(2).AddMinutes(6));

        Assert.True(duplicateSettlement.IsFailure);
        Assert.Equal(DomainErrorCode.ValidationError, duplicateSettlement.Error?.Code);

        var sameUser = UserId.New();
        var dupUserPred1 = CreatePrediction(ev.Id, ev.Outcomes[0].Id, 100, "d1000001", Now.AddHours(1), sameUser, 2.50m);
        var dupUserPred2 = CreatePrediction(ev.Id, ev.Outcomes[1].Id, 100, "d1000002", Now.AddHours(2), sameUser, 1.50m);
        var canceledPred = CreatePrediction(ev.Id, ev.Outcomes[0].Id, 100, "d1000003", Now.AddHours(3), sameUser, 2.00m);
        Assert.True(canceledPred.Cancel(Now.AddHours(4)).IsSuccess);

        var multiUserSettlement = settlementService.SettleEvent(
            resolved.Value.Resolution,
            [dupUserPred1, dupUserPred2, canceledPred],
            new LockedCoefficientPayoutPolicy(),
            Now.AddDays(2));

        Assert.True(multiUserSettlement.IsSuccess);
        Assert.Equal(2, multiUserSettlement.Value.Count);
        Assert.Equal(250, multiUserSettlement.Value.Single(s => s.PredictionId == dupUserPred1.Id).PayoutAmount.Value);
        Assert.Equal(0, multiUserSettlement.Value.Single(s => s.PredictionId == dupUserPred2.Id).PayoutAmount.Value);
        Assert.DoesNotContain(multiUserSettlement.Value, s => s.PredictionId == canceledPred.Id);
    }

    [Fact]
    public void EventSettlementService_WhenNoWinningStakes_MarksPoolReturnAndCreditsRefundWithoutInflatingWins()
    {
        var eventId = EventId.New();
        var yesOutcome = OutcomeId.New();
        var noOutcome = OutcomeId.New();
        var moderatorId = UserId.New();

        var resolution = EventResolution.Create(
            eventId,
            yesOutcome,
            FactSummary.Create("Неожиданный исход подтверждён протоколом.").Value,
            null,
            moderatorId,
            Now.AddDays(2)).Value;

        var loserUserId = UserId.New();
        var loserWallet = Wallet.CreateWithWelcomeBonus(loserUserId, Now, Points.FromTrusted(600)).Value;
        var loserPred = CreatePrediction(eventId, noOutcome, 400, "n1000001", Now.AddHours(1), loserUserId);
        Assert.True(loserWallet.DebitForPrediction(Points.FromTrusted(400), loserPred.Id, "Спор", Now.AddHours(1))
            .IsSuccess);
        loserWallet.ClearRecordedEntries();

        var freeWinnerPred = CreatePrediction(eventId, yesOutcome, 0, "n1000002", Now.AddHours(2));

        var settlementService = new EventSettlementService();
        var settledResult = settlementService.SettleEvent(
            resolution,
            [loserPred, freeWinnerPred],
            new ParimutuelPoolPayoutPolicy(),
            Now.AddDays(2).AddMinutes(1));

        Assert.True(settledResult.IsSuccess);
        var loserSettlement = settledResult.Value.Single(s => s.PredictionId == loserPred.Id);
        Assert.False(loserSettlement.IsWin);
        Assert.True(loserSettlement.IsPoolReturn);
        Assert.Equal(400, loserSettlement.PayoutAmount.Value);

        var freeWinnerSettlement = settledResult.Value.Single(s => s.PredictionId == freeWinnerPred.Id);
        Assert.True(freeWinnerSettlement.IsWin);
        Assert.False(freeWinnerSettlement.IsPoolReturn);
        Assert.Equal(0, freeWinnerSettlement.PayoutAmount.Value);

        // Apply settlement to wallet -> credits Refund idempotently
        Assert.True(settlementService
            .ApplySettlementToWallet(loserSettlement, loserWallet, "Спор", Now.AddDays(2).AddMinutes(2)).IsSuccess);
        Assert.True(settlementService
            .ApplySettlementToWallet(loserSettlement, loserWallet, "Спор", Now.AddDays(2).AddMinutes(3)).IsSuccess);
        Assert.Equal(600, loserWallet.Balance.Value);
        var entry = Assert.Single(loserWallet.RecordedEntries);
        Assert.Equal(LedgerReason.Refund, entry.Reason);
        Assert.Equal(400, entry.AmountDelta.Value);
    }

    [Fact]
    public void EventModerationAndRefundServices_EnforceAuditAndIdempotentBatchRefunds()
    {
        var moderator = User.RegisterWithEmail(
            UserId.New(),
            Username.Create("mod_audit").Value,
            DisplayName.Create("Модератор").Value,
            EmailAddress.Create("mod_audit@sporim.ru").Value,
            Now,
            UserRole.Moderator).Value;

        var moderationService = new EventModerationService();
        var created = moderationService.CreateDraft(
            moderator,
            EventId.New(),
            EventSlug.Create("cancel-refund-test").Value,
            EventCategory.Esports,
            EventTitle.Create("Состоится ли шоу-матч в субботу?").Value,
            "Описание шоу-матча",
            "По трансляции организатора",
            EventSchedule.Create(Now.AddDays(3), Now.AddDays(2)).Value,
            [
                OutcomeDraft.Create(OutcomeCode.Create("YES").Value, "Да", 1).Value,
                OutcomeDraft.Create(OutcomeCode.Create("NO").Value, "Нет", 2).Value
            ],
            Now);
        Assert.True(created.IsSuccess);
        Assert.Equal(AuditAction.EventDraftCreated, created.Value.AuditLog.Action);

        var ev = created.Value.Event;
        var updatedAudit = moderationService.UpdateDraft(
            ev,
            moderator,
            ev.Title,
            ev.Category,
            "Уточнённое описание шоу-матча",
            ev.ResolutionRules,
            ev.Schedule,
            Now.AddMinutes(5));
        Assert.True(updatedAudit.IsSuccess);
        Assert.Equal(AuditAction.EventDraftUpdated, updatedAudit.Value.Action);

        var deleteAudit = moderationService.PrepareDeleteDraft(ev, moderator, false, Now.AddMinutes(6));
        Assert.True(deleteAudit.IsSuccess);
        Assert.Equal(AuditAction.EventDraftDeleted, deleteAudit.Value.Action);

        var publishedAudit = moderationService.PublishEvent(ev, moderator, Now.AddMinutes(10));
        Assert.True(publishedAudit.IsSuccess);
        Assert.Equal(AuditAction.EventPublished, publishedAudit.Value.Action);

        var user1 = UserId.New();
        var wallet1 = Wallet.CreateWithWelcomeBonus(user1, Now, Points.FromTrusted(1000)).Value;
        var pred1 = CreatePrediction(ev.Id, ev.Outcomes[0].Id, 350, "c1000001", Now.AddHours(1), user1);
        Assert.True(wallet1.DebitForPrediction(Points.FromTrusted(350), pred1.Id, ev.Title.Value, Now.AddHours(1))
            .IsSuccess);
        wallet1.ClearRecordedEntries();

        var freePred = CreatePrediction(ev.Id, ev.Outcomes[1].Id, 0, "c1000002", Now.AddHours(2));

        var refundService = new EventRefundService();
        var wallets = new Dictionary<UserId, Wallet> { [user1] = wallet1 };

        // Cannot refund while event is still Open
        Assert.True(refundService.RefundCanceledEvent(ev, [pred1, freePred], wallets, Now.AddHours(3)).IsFailure);

        var cancelAudit =
            moderationService.CancelEvent(ev, moderator, "Организатор отменил шоу-матч.", Now.AddHours(3));
        Assert.True(cancelAudit.IsSuccess);
        Assert.Equal(AuditAction.EventCanceled, cancelAudit.Value.Action);

        var firstRefund = refundService.RefundCanceledEvent(ev, [pred1, freePred], wallets, Now.AddHours(4));
        Assert.True(firstRefund.IsSuccess);
        Assert.Single(firstRefund.Value, user1);
        Assert.Equal(1000, wallet1.Balance.Value);

        // Second execution (Hangfire retry) is idempotent
        var retryRefund =
            refundService.RefundCanceledEvent(ev, [pred1, freePred], wallets, Now.AddHours(4).AddSeconds(10));
        Assert.True(retryRefund.IsSuccess);
        Assert.Empty(retryRefund.Value);
        Assert.Equal(1000, wallet1.Balance.Value);
        Assert.Single(wallet1.RecordedEntries);

        // UGC rejection audit
        var ugc = PredictionEvent.SubmitUgcProposal(
            EventId.New(),
            EventSlug.Create("ugc-test-reject").Value,
            UserId.New(),
            EventCategory.StudentUgc,
            EventTitle.Create("Будет ли перенос лекции в пятницу?").Value,
            "Описание спора",
            "По расписанию деканата",
            EventSchedule.Create(Now.AddDays(4), Now.AddDays(3)).Value,
            [
                OutcomeDraft.Create(OutcomeCode.Create("YES").Value, "Да", 1).Value,
                OutcomeDraft.Create(OutcomeCode.Create("NO").Value, "Нет", 2).Value
            ],
            Now).Value;

        var rejectAudit = moderationService.RejectUgcProposal(ugc, moderator, "Нет публичного источника проверки.",
            Now.AddMinutes(20));
        Assert.True(rejectAudit.IsSuccess);
        Assert.Equal(AuditAction.UgcRejected, rejectAudit.Value.Action);
    }

    private static Prediction CreatePrediction(
        EventId eventId,
        OutcomeId outcomeId,
        long stake,
        string shortCode,
        DateTimeOffset createdAtUtc,
        UserId? userId = null,
        decimal coefficient = PredictionPricing.DefaultCoefficient)
    {
        return Prediction.Create(
            PredictionId.New(),
            ShortCode.Create(shortCode).Value,
            userId ?? UserId.New(),
            eventId,
            outcomeId,
            Points.FromTrusted(stake),
            null,
            null,
            IdempotencyKey.New(),
            createdAtUtc,
            coefficient).Value;
    }
}
