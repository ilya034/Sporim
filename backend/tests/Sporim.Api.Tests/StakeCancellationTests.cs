using Sporim.Api.Contracts;
using Sporim.Api.State;
using Xunit;

namespace Sporim.Api.Tests;

public sealed class StakeCancellationTests
{
    [Theory]
    [InlineData(1.5, 20, 82)]
    [InlineData(1.51, 30, 72)]
    [InlineData(1.99, 30, 72)]
    [InlineData(2, 50, 51)]
    public void Quote_UsesCoefficientBoundariesAndRoundsDown(double coefficient, int deduction, int refund)
    {
        var quote = StakeCancellation.Quote(103, (decimal)coefficient);
        Assert.Equal(deduction, quote.DeductionPercent);
        Assert.Equal(refund, quote.RefundAmount);
    }

    [Fact]
    public void Cancel_RefundsOnce_RemainsInHistory_AndSkipsSettlement()
    {
        var store = new MockStore();
        var user = MockStore.VanyaUserId;
        var eventId = MockStore.GrandFinalEventId;
        var outcomeId = MockStore.GrandFinalYesOutcomeId;
        var created = store.CreatePrediction(eventId, user, Guid.NewGuid().ToString(),
            new CreatePredictionRequest(outcomeId, 100)).Value!;
        var id = created.Prediction.Id;

        Assert.Equal(404, store.CancelPrediction(id, MockStore.ArtemUserId).StatusCode);
        var canceled = store.CancelPrediction(id, user).Value!;
        Assert.NotNull(canceled.Prediction.CanceledAt);
        Assert.Equal(70L, canceled.Prediction.CancellationQuote!.RefundAmount);
        Assert.Equal(created.UpdatedBalance + 70, canceled.UpdatedBalance);

        var second = store.CreatePrediction(eventId, user, Guid.NewGuid().ToString(),
            new CreatePredictionRequest(outcomeId, 100)).Value!;
        Assert.NotEqual(id, second.Prediction.Id);
        Assert.Equal(canceled.UpdatedBalance - 100, second.UpdatedBalance);

        var resolved = store.ResolveEvent(MockStore.ModeratorUserId, eventId,
            new ResolveEventRequest(outcomeId, "Событие завершилось победой выбранной команды.", null));
        Assert.True(resolved.IsSuccess);
        var replay = store.CancelPrediction(id, user).Value!;
        Assert.Equal(canceled.Prediction.CanceledAt, replay.Prediction.CanceledAt);
        Assert.Equal(created.Prediction.CreatedAt, replay.Prediction.CreatedAt);
        Assert.Null(replay.Prediction.IsWin);
        Assert.Equal(second.UpdatedBalance + 180, replay.UpdatedBalance);
        var wallet = store.GetWallet(user).Value!;
        Assert.Equal(replay.UpdatedBalance, wallet.Balance);
        Assert.Single(wallet.Transactions, t =>
            t.Reason == LedgerReason.Refund && t.ReferenceId == id && t.AmountDelta == 70);
    }

    [Fact]
    public void Cancel_AfterDeadline_RejectsAndLeavesBalanceIntact()
    {
        var store = new MockStore();
        var user = MockStore.VanyaUserId;
        var eventId = MockStore.GrandFinalEventId;
        var created = store.CreatePrediction(eventId, user, Guid.NewGuid().ToString(),
            new CreatePredictionRequest(MockStore.GrandFinalYesOutcomeId, 100)).Value!;
        Assert.True(store.ExpireEventDeadlineForDemo(eventId).IsSuccess);
        Assert.Equal(409, store.CancelPrediction(created.Prediction.Id, user).StatusCode);
        Assert.Equal(created.UpdatedBalance, store.GetWallet(user).Value!.Balance);
    }
}
