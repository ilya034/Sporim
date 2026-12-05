using Sporim.Domain.Events;
using Sporim.Domain.Events.DomainEvents;
using Sporim.Domain.Events.Enums;
using Sporim.Domain.Events.ValueObjects;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;
using Xunit;

namespace Sporim.Domain.Tests;

public sealed class EventsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void EventSlug_FromTitle_TransliteratesCyrillicToKebabCase()
    {
        var result = EventSlug.FromTitle("Победит ли Команда А в финале 2026?");

        Assert.True(result.IsSuccess);
        Assert.Equal("pobedit-li-komanda-a-v-finale-2026", result.Value.Value);
    }

    [Fact]
    public void EventSchedule_RejectsAcceptUntilAfterEventDate()
    {
        var result = EventSchedule.Create(
            Now.AddHours(2),
            Now.AddHours(3));

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrorCode.ValidationError, result.Error?.Code);
    }

    [Fact]
    public void PredictionEvent_RejectsLessThanTwoOutcomesOrDuplicateCodes()
    {
        var singleOutcome = new[]
        {
            OutcomeDraft.Create(OutcomeCode.Create("YES").Value, "Да", 1).Value
        };

        var singleResult = PredictionEvent.CreateDraft(
            EventId.New(),
            EventSlug.Create("single-outcome").Value,
            UserId.New(),
            EventCategory.Esports,
            EventTitle.Create("Победит ли команда А в финале?").Value,
            "Описание",
            "Правила",
            EventSchedule.Create(Now.AddDays(2), Now.AddDays(1)).Value,
            singleOutcome,
            Now);

        Assert.True(singleResult.IsFailure);
        Assert.Equal(DomainErrorCode.ValidationError, singleResult.Error?.Code);

        var duplicateOutcomes = new[]
        {
            OutcomeDraft.Create(OutcomeCode.Create("yes").Value, "Да", 1).Value,
            OutcomeDraft.Create(OutcomeCode.Create("YES").Value, "Тоже да", 2).Value
        };

        var duplicateResult = PredictionEvent.CreateDraft(
            EventId.New(),
            EventSlug.Create("dup-outcome").Value,
            UserId.New(),
            EventCategory.Esports,
            EventTitle.Create("Победит ли команда А в финале?").Value,
            "Описание",
            "Правила",
            EventSchedule.Create(Now.AddDays(2), Now.AddDays(1)).Value,
            duplicateOutcomes,
            Now);

        Assert.True(duplicateResult.IsFailure);
        Assert.Equal(DomainErrorCode.ValidationError, duplicateResult.Error?.Code);
    }

    [Fact]
    public void PredictionEvent_LazyDeadlineEvaluation_TransitionsEffectiveStatusToAwaitingResult()
    {
        var ev = CreateDraftEvent(Now.AddHours(2), Now.AddHours(4));
        var publishResult = ev.Publish(Now);

        Assert.True(publishResult.IsSuccess);
        Assert.Equal(EventStatus.Open, ev.GetEffectiveStatus(Now.AddHours(1)));
        Assert.True(ev.CanAcceptPredictions(Now.AddHours(1)));

        Assert.Equal(EventStatus.AwaitingResult, ev.GetEffectiveStatus(Now.AddHours(2)));
        Assert.False(ev.CanAcceptPredictions(Now.AddHours(2)));

        var closeResult = ev.CloseAcceptance(Now.AddHours(2));
        Assert.True(closeResult.IsSuccess);
        Assert.Equal(EventStatus.AwaitingResult, ev.Status);
        Assert.Contains(ev.DomainEvents, e => e is EventAcceptanceClosedDomainEvent);
    }

    [Fact]
    public void PredictionEvent_CannotUpdateOrDeleteAfterPublishing()
    {
        var ev = CreateDraftEvent(Now.AddDays(1), Now.AddDays(2));
        Assert.True(ev.EnsureCanBeDeleted(false).IsSuccess);
        Assert.True(ev.EnsureCanBeDeleted(true).IsFailure);

        Assert.True(ev.Publish(Now).IsSuccess);

        var updateResult = ev.UpdateDraft(
            EventTitle.Create("Попытка изменить опубликованное событие").Value,
            EventCategory.Macro,
            "Новое описание",
            "Новые правила",
            EventSchedule.Create(Now.AddDays(3), Now.AddDays(2)).Value);

        Assert.True(updateResult.IsFailure);
        Assert.Equal(DomainErrorCode.InvalidDraftState, updateResult.Error?.Code);

        var deleteResult = ev.EnsureCanBeDeleted(false);
        Assert.True(deleteResult.IsFailure);
        Assert.Equal(DomainErrorCode.InvalidDraftState, deleteResult.Error?.Code);
    }

    [Fact]
    public void PredictionEvent_UgcProposalCanBeRejectedWithCommentOrCanceledAfterPublish()
    {
        var ugc = PredictionEvent.SubmitUgcProposal(
            EventId.New(),
            EventSlug.Create("ugc-exam-proposal").Value,
            UserId.New(),
            EventCategory.StudentUgc,
            EventTitle.Create("Будет ли больше 10 автоматов на потоке?").Value,
            "Описание студенческого спора",
            "По ведомости кафедры",
            EventSchedule.Create(Now.AddDays(10), Now.AddDays(8)).Value,
            DefaultOutcomes(),
            Now).Value;

        Assert.Equal(EventStatus.OnModeration, ugc.Status);
        Assert.True(ugc.Reject("   ", Now).IsFailure);
        Assert.True(ugc.Reject("Нечёткие правила проверки исхода.", Now.AddMinutes(10)).IsSuccess);
        Assert.Equal(EventStatus.Rejected, ugc.Status);
        Assert.Contains(ugc.DomainEvents, e => e is EventRejectedDomainEvent);

        var openEvent = CreateDraftEvent(Now.AddDays(1), Now.AddDays(2));
        Assert.True(openEvent.Publish(Now).IsSuccess);
        Assert.True(openEvent.Cancel("Матч отменён организаторами.", Now.AddHours(1)).IsSuccess);
        Assert.Equal(EventStatus.Canceled, openEvent.Status);
        Assert.Contains(openEvent.DomainEvents, e => e is EventCanceledDomainEvent);
    }

    [Fact]
    public void FavoriteEvent_CreatesValidBookmarkAndRejectsEmptyIds()
    {
        var valid = FavoriteEvent.Create(UserId.New(), EventId.New(), Now);
        Assert.True(valid.IsSuccess);

        var invalidUser = FavoriteEvent.Create(new UserId(Guid.Empty), EventId.New(), Now);
        Assert.True(invalidUser.IsFailure);

        var invalidEvent = FavoriteEvent.Create(UserId.New(), new EventId(Guid.Empty), Now);
        Assert.True(invalidEvent.IsFailure);

        var explicitEmptyFavoriteId =
            FavoriteEvent.Create(UserId.New(), EventId.New(), Now, new FavoriteEventId(Guid.Empty));
        Assert.True(explicitEmptyFavoriteId.IsFailure);
    }

    [Fact]
    public void PredictionEvent_UpdateDraft_PreservesOutcomeIdsAndRejectsDuplicateSortOrdersOrInvalidTexts()
    {
        Assert.True(EventSchedule.Create(default, Now).IsFailure);

        var ev = CreateDraftEvent(Now.AddDays(1), Now.AddDays(2));
        var originalYesId = ev.Outcomes.Single(o => o.Code.Value == "YES").Id;
        var originalNoId = ev.Outcomes.Single(o => o.Code.Value == "NO").Id;

        var duplicateSortOrder = ev.UpdateDraft(
            ev.Title,
            ev.Category,
            ev.Description,
            ev.ResolutionRules,
            ev.Schedule,
            [
                OutcomeDraft.Create(OutcomeCode.Create("YES").Value, "Да", 1).Value,
                OutcomeDraft.Create(OutcomeCode.Create("NO").Value, "Нет", 1).Value
            ]);
        Assert.True(duplicateSortOrder.IsFailure);

        var foreignOutcomeId = ev.UpdateDraft(
            ev.Title,
            ev.Category,
            ev.Description,
            ev.ResolutionRules,
            ev.Schedule,
            [
                OutcomeDraft.Create(OutcomeCode.Create("YES").Value, "Да", 1, OutcomeId.New()).Value,
                OutcomeDraft.Create(OutcomeCode.Create("NO").Value, "Нет", 2).Value
            ]);
        Assert.True(foreignOutcomeId.IsFailure);

        var tooShortDescription = ev.UpdateDraft(
            ev.Title,
            ev.Category,
            "а",
            ev.ResolutionRules,
            ev.Schedule);
        Assert.True(tooShortDescription.IsFailure);

        var validUpdate = ev.UpdateDraft(
            ev.Title,
            ev.Category,
            "Обновлённое подробное описание",
            "Обновлённые правила расчёта",
            ev.Schedule,
            [
                OutcomeDraft.Create(OutcomeCode.Create("YES").Value, "Да — Победа", 1).Value,
                OutcomeDraft.Create(OutcomeCode.Create("NO").Value, "Нет — Поражение", 2).Value,
                OutcomeDraft.Create(OutcomeCode.Create("DRAW").Value, "Ничья", 3).Value
            ]);

        Assert.True(validUpdate.IsSuccess);
        Assert.Equal(originalYesId, ev.Outcomes.Single(o => o.Code.Value == "YES").Id);
        Assert.Equal(originalNoId, ev.Outcomes.Single(o => o.Code.Value == "NO").Id);
        Assert.Equal(3, ev.Outcomes.Count);
    }

    private static PredictionEvent CreateDraftEvent(DateTimeOffset acceptUntil, DateTimeOffset eventDate)
    {
        return PredictionEvent.CreateDraft(
            EventId.New(),
            EventSlug.Create("grand-final-match").Value,
            UserId.New(),
            EventCategory.Esports,
            EventTitle.Create("Победит ли команда А в гранд-финале?").Value,
            "Описание финального матча",
            "По официальному протоколу турнира",
            EventSchedule.Create(eventDate, acceptUntil).Value,
            DefaultOutcomes(),
            Now).Value;
    }

    private static OutcomeDraft[] DefaultOutcomes()
    {
        return
        [
            OutcomeDraft.Create(OutcomeCode.Create("YES").Value, "Да — Команда А победит", 1).Value,
            OutcomeDraft.Create(OutcomeCode.Create("NO").Value, "Нет — Команда А проиграет", 2).Value
        ];
    }
}
