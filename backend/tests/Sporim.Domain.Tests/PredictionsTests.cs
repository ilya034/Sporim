using Sporim.Domain.Events;
using Sporim.Domain.Events.Enums;
using Sporim.Domain.Events.ValueObjects;
using Sporim.Domain.IdentityWallet;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Predictions;
using Sporim.Domain.Predictions.DomainEvents;
using Sporim.Domain.Predictions.ValueObjects;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;
using Xunit;

namespace Sporim.Domain.Tests;

public sealed class PredictionsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ValueObjects_ValidateShortCodeProbabilityAndThesis()
    {
        Assert.True(ShortCode.Create("k9x2mP8q").IsSuccess);
        Assert.True(ShortCode.Create("short").IsFailure);
        Assert.True(ShortCode.Create("k9x2mP8!").IsFailure);

        Assert.True(EstimatedProbability.Create(1).IsSuccess);
        Assert.True(EstimatedProbability.Create(99).IsSuccess);
        Assert.True(EstimatedProbability.Create(0).IsFailure);
        Assert.True(EstimatedProbability.Create(100).IsFailure);

        Assert.Null(ThesisText.CreateOptional("   ").Value);
        Assert.Equal("Сильные драфты", ThesisText.CreateOptional("  Сильные драфты  ").Value?.Value);
        Assert.True(ThesisText.CreateOptional(new string('a', 501)).IsFailure);
    }

    [Fact]
    public void PlacePrediction_DebitsWalletCreatesImmutablePredictionAndRaisesEvent()
    {
        var ev = CreateOpenEvent();
        var wallet = Wallet.CreateWithWelcomeBonus(UserId.New(), Now, Points.FromTrusted(1000)).Value;
        wallet.ClearRecordedEntries();

        var service = new PredictionPlacementService();
        var outcomeId = ev.Outcomes[0].Id;

        var result = service.PlacePrediction(
            ev,
            wallet,
            outcomeId,
            Points.FromTrusted(250),
            EstimatedProbability.Create(75).Value,
            ThesisText.CreateOptional("Команда А не проиграла ни одной карты.").Value,
            IdempotencyKey.New(),
            ShortCode.Create("k9x2mP8q").Value,
            Now.AddMinutes(30));

        Assert.True(result.IsSuccess);
        var prediction = result.Value;
        Assert.Equal(750, wallet.Balance.Value);
        Assert.Single(wallet.RecordedEntries);
        Assert.Equal(-250, wallet.RecordedEntries.First().AmountDelta.Value);
        Assert.Equal(outcomeId, prediction.OutcomeId);
        Assert.Equal(250, prediction.StakeAmount.Value);
        Assert.Contains(prediction.DomainEvents, e => e is PredictionCreatedDomainEvent);
    }

    [Fact]
    public void PlacePrediction_AfterDeadline_ReturnsEventClosedWithoutMutatingWallet()
    {
        var ev = CreateOpenEvent();
        var wallet = Wallet.CreateWithWelcomeBonus(UserId.New(), Now, Points.FromTrusted(1000)).Value;
        wallet.ClearRecordedEntries();

        var service = new PredictionPlacementService();
        var result = service.PlacePrediction(
            ev,
            wallet,
            ev.Outcomes[0].Id,
            Points.FromTrusted(200),
            null,
            null,
            IdempotencyKey.New(),
            ShortCode.Create("m4p9xL2v").Value,
            ev.Schedule.AcceptUntilUtc);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrorCode.EventClosed, result.Error?.Code);
        Assert.Equal(1000, wallet.Balance.Value);
        Assert.Empty(wallet.RecordedEntries);
    }

    [Fact]
    public void PlacePrediction_WithForeignOutcome_ReturnsValidationErrorWithoutMutatingWallet()
    {
        var ev = CreateOpenEvent();
        var wallet = Wallet.CreateWithWelcomeBonus(UserId.New(), Now, Points.FromTrusted(1000)).Value;
        wallet.ClearRecordedEntries();

        var service = new PredictionPlacementService();
        var result = service.PlacePrediction(
            ev,
            wallet,
            OutcomeId.New(),
            Points.FromTrusted(100),
            null,
            null,
            IdempotencyKey.New(),
            ShortCode.Create("w7n3qR5z").Value,
            Now.AddMinutes(5));

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrorCode.ValidationError, result.Error?.Code);
        Assert.Equal(1000, wallet.Balance.Value);
        Assert.Empty(wallet.RecordedEntries);
    }

    [Fact]
    public void PlacePrediction_WithDefaultIdempotencyKeyOrProbability_FailsWithoutMutatingWallet()
    {
        var ev = CreateOpenEvent();
        var wallet = Wallet.CreateWithWelcomeBonus(UserId.New(), Now, Points.FromTrusted(1000)).Value;
        wallet.ClearRecordedEntries();

        var service = new PredictionPlacementService();

        var emptyKeyResult = service.PlacePrediction(
            ev,
            wallet,
            ev.Outcomes[0].Id,
            Points.FromTrusted(250),
            null,
            null,
            default,
            ShortCode.Create("a1b2c3d4").Value,
            Now.AddMinutes(5));

        Assert.True(emptyKeyResult.IsFailure);
        Assert.Equal(DomainErrorCode.ValidationError, emptyKeyResult.Error?.Code);
        Assert.Equal(1000, wallet.Balance.Value);
        Assert.Empty(wallet.RecordedEntries);

        var invalidProbResult = service.PlacePrediction(
            ev,
            wallet,
            ev.Outcomes[0].Id,
            Points.FromTrusted(250),
            default(EstimatedProbability),
            null,
            IdempotencyKey.New(),
            ShortCode.Create("a1b2c3d5").Value,
            Now.AddMinutes(5));

        Assert.True(invalidProbResult.IsFailure);
        Assert.Equal(DomainErrorCode.ValidationError, invalidProbResult.Error?.Code);
        Assert.Equal(1000, wallet.Balance.Value);
        Assert.Empty(wallet.RecordedEntries);

        var explicitEmptyPredictionId = service.PlacePrediction(
            ev,
            wallet,
            ev.Outcomes[0].Id,
            Points.FromTrusted(100),
            null,
            null,
            IdempotencyKey.New(),
            ShortCode.Create("a1b2c3d6").Value,
            Now.AddMinutes(5),
            new PredictionId(Guid.Empty));
        Assert.True(explicitEmptyPredictionId.IsFailure);
    }

    [Fact]
    public void PlaceOrReplayPrediction_HandlesIdempotentRetriesAndRejectsForeignIdempotencyKey()
    {
        var ev = CreateOpenEvent();
        var wallet = Wallet.CreateWithWelcomeBonus(UserId.New(), Now, Points.FromTrusted(1000)).Value;
        wallet.ClearRecordedEntries();

        var service = new PredictionPlacementService();
        var idempotencyKey = IdempotencyKey.New();

        var initial = service.PlaceOrReplayPrediction(
            ev,
            wallet,
            ev.Outcomes[0].Id,
            Points.FromTrusted(250),
            EstimatedProbability.Create(70).Value,
            ThesisText.CreateOptional("Первый запрос").Value,
            idempotencyKey,
            ShortCode.Create("r1b2c3d4").Value,
            Now.AddMinutes(10));

        Assert.True(initial.IsSuccess);
        Assert.False(initial.Value.IsDuplicateReplay);
        Assert.Equal(750, initial.Value.UpdatedBalance.Value);

        // Scenario A5: retry with same Idempotency-Key even after deadline returns saved prediction without second debit
        var replayAfterDeadline = service.PlaceOrReplayPrediction(
            ev,
            wallet,
            ev.Outcomes[0].Id,
            Points.FromTrusted(250),
            EstimatedProbability.Create(70).Value,
            ThesisText.CreateOptional("Первый запрос").Value,
            idempotencyKey,
            ShortCode.Create("r9z9z9z9").Value,
            ev.Schedule.AcceptUntilUtc.AddMinutes(5),
            initial.Value.Prediction);

        Assert.True(replayAfterDeadline.IsSuccess);
        Assert.True(replayAfterDeadline.Value.IsDuplicateReplay);
        Assert.Equal(initial.Value.Prediction.Id, replayAfterDeadline.Value.Prediction.Id);
        Assert.Equal(750, wallet.Balance.Value);

        // Scenario A6: second attempt with a new key on the same event returns existing prediction
        var secondAttempt = service.PlaceOrReplayPrediction(
            ev,
            wallet,
            ev.Outcomes[1].Id,
            Points.FromTrusted(400),
            null,
            null,
            IdempotencyKey.New(),
            ShortCode.Create("r8y8y8y8").Value,
            Now.AddMinutes(15),
            existingByUserAndEvent: initial.Value.Prediction);

        Assert.True(secondAttempt.IsSuccess);
        Assert.True(secondAttempt.Value.IsDuplicateReplay);
        Assert.Equal(initial.Value.Prediction.Id, secondAttempt.Value.Prediction.Id);
        Assert.Equal(750, wallet.Balance.Value);

        // Foreign Idempotency-Key belonging to another user is rejected
        var otherWallet = Wallet.CreateWithWelcomeBonus(UserId.New(), Now, Points.FromTrusted(1000)).Value;
        var foreignKeyAttempt = service.PlaceOrReplayPrediction(
            ev,
            otherWallet,
            ev.Outcomes[0].Id,
            Points.FromTrusted(100),
            null,
            null,
            idempotencyKey,
            ShortCode.Create("r7x7x7x7").Value,
            Now.AddMinutes(12),
            initial.Value.Prediction);

        Assert.True(foreignKeyAttempt.IsFailure);
        Assert.Equal(DomainErrorCode.ValidationError, foreignKeyAttempt.Error?.Code);
    }

    private static PredictionEvent CreateOpenEvent()
    {
        var ev = PredictionEvent.CreateDraft(
            EventId.New(),
            EventSlug.Create("team-a-grand-final").Value,
            UserId.New(),
            EventCategory.Esports,
            EventTitle.Create("Победит ли команда А в финале турнира?").Value,
            "Финальный матч Bo5",
            "По официальному протоколу",
            EventSchedule.Create(Now.AddDays(2), Now.AddDays(1)).Value,
            [
                OutcomeDraft.Create(OutcomeCode.Create("YES").Value, "Да", 1).Value,
                OutcomeDraft.Create(OutcomeCode.Create("NO").Value, "Нет", 2).Value
            ],
            Now).Value;

        Assert.True(ev.Publish(Now).IsSuccess);
        return ev;
    }
}
