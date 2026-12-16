using Sporim.Domain.Events.DomainEvents;
using Sporim.Domain.Events.Enums;
using Sporim.Domain.Events.ValueObjects;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Events;

public sealed class PredictionEvent : AggregateRoot<EventId>
{
    public const int MinimumOutcomesCount = 2;
    public const int MinDescriptionLength = 3;
    public const int MaxDescriptionLength = 5000;
    public const int MinResolutionRulesLength = 3;
    public const int MaxResolutionRulesLength = 5000;
    public const int MaxModeratorCommentLength = 1000;

    private readonly List<EventOutcome> _outcomes = [];

    private PredictionEvent(
        EventId id,
        EventSlug slug,
        UserId creatorId,
        EventCategory category,
        EventTitle title,
        string description,
        string resolutionRules,
        EventStatus status,
        EventSchedule schedule,
        IReadOnlyCollection<EventOutcome> outcomes,
        DateTimeOffset createdAtUtc,
        string? moderatorComment = null)
        : base(id)
    {
        Slug = slug;
        CreatorId = creatorId;
        Category = category;
        Title = title;
        Description = description;
        ResolutionRules = resolutionRules;
        Status = status;
        Schedule = schedule;
        CreatedAtUtc = createdAtUtc.ToUniversalTime();
        ModeratorComment = moderatorComment;
        _outcomes.AddRange(outcomes.OrderBy(o => o.SortOrder));
    }

    public EventSlug Slug { get; private set; }
    public UserId CreatorId { get; }
    public EventCategory Category { get; private set; }
    public EventTitle Title { get; private set; }
    public string Description { get; private set; }
    public string ResolutionRules { get; private set; }
    public EventStatus Status { get; private set; }
    public EventSchedule Schedule { get; private set; }
    public string? ModeratorComment { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; }
    public IReadOnlyList<EventOutcome> Outcomes => _outcomes.AsReadOnly();

    public static Result<PredictionEvent> CreateDraft(
        EventId id,
        EventSlug slug,
        UserId creatorId,
        EventCategory category,
        EventTitle title,
        string description,
        string resolutionRules,
        EventSchedule schedule,
        IReadOnlyCollection<OutcomeDraft> outcomes,
        DateTimeOffset utcNow)
    {
        return CreateInternal(
            id,
            slug,
            creatorId,
            category,
            title,
            description,
            resolutionRules,
            EventStatus.Draft,
            schedule,
            outcomes,
            utcNow);
    }

    public static Result<PredictionEvent> SubmitUgcProposal(
        EventId id,
        EventSlug slug,
        UserId creatorId,
        EventCategory category,
        EventTitle title,
        string description,
        string resolutionRules,
        EventSchedule schedule,
        IReadOnlyCollection<OutcomeDraft> outcomes,
        DateTimeOffset utcNow)
    {
        return CreateInternal(
            id,
            slug,
            creatorId,
            category,
            title,
            description,
            resolutionRules,
            EventStatus.OnModeration,
            schedule,
            outcomes,
            utcNow);
    }

    public static PredictionEvent Rehydrate(
        EventId id,
        EventSlug slug,
        UserId creatorId,
        EventCategory category,
        EventTitle title,
        string description,
        string resolutionRules,
        EventStatus status,
        EventSchedule schedule,
        IReadOnlyCollection<EventOutcome> outcomes,
        DateTimeOffset createdAtUtc,
        string? moderatorComment = null)
    {
        if (id.IsEmpty)
        {
            throw new ArgumentException("Идентификатор события не может быть пустым.", nameof(id));
        }

        if (creatorId.IsEmpty)
        {
            throw new ArgumentException("Идентификатор автора события не может быть пустым.", nameof(creatorId));
        }

        ArgumentNullException.ThrowIfNull(slug);
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(schedule);
        ArgumentNullException.ThrowIfNull(outcomes);

        if (!Enum.IsDefined(category))
        {
            throw new ArgumentOutOfRangeException(nameof(category), "Указана неизвестная категория события.");
        }

        if (!Enum.IsDefined(status))
        {
            throw new ArgumentOutOfRangeException(nameof(status), "Указан неизвестный статус события.");
        }

        if (outcomes.Count < MinimumOutcomesCount)
        {
            throw new ArgumentException($"Событие должно содержать минимум {MinimumOutcomesCount} варианта исхода.",
                nameof(outcomes));
        }

        return new PredictionEvent(
            id,
            slug,
            creatorId,
            category,
            title,
            description,
            resolutionRules,
            status,
            schedule,
            outcomes,
            createdAtUtc,
            moderatorComment);
    }

    private static Result<PredictionEvent> CreateInternal(
        EventId id,
        EventSlug slug,
        UserId creatorId,
        EventCategory category,
        EventTitle title,
        string description,
        string resolutionRules,
        EventStatus initialStatus,
        EventSchedule schedule,
        IReadOnlyCollection<OutcomeDraft> outcomes,
        DateTimeOffset utcNow)
    {
        ArgumentNullException.ThrowIfNull(slug);
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(schedule);

        if (id.IsEmpty)
        {
            return Result<PredictionEvent>.Failure(DomainError.Validation("eventId",
                "Идентификатор события не может быть пустым."));
        }

        if (creatorId.IsEmpty)
        {
            return Result<PredictionEvent>.Failure(DomainError.Validation("creatorId",
                "Идентификатор автора события не может быть пустым."));
        }

        if (!Enum.IsDefined(category))
        {
            return Result<PredictionEvent>.Failure(DomainError.Validation("category",
                "Указана неизвестная категория события."));
        }

        var textValidation = ValidateTexts(description, resolutionRules);
        if (textValidation.IsFailure)
        {
            return Result<PredictionEvent>.Failure(textValidation.Error!);
        }

        var outcomesResult = BuildOutcomes(id, outcomes);
        if (outcomesResult.IsFailure)
        {
            return Result<PredictionEvent>.Failure(outcomesResult.Error!);
        }

        return Result<PredictionEvent>.Success(new PredictionEvent(
            id,
            slug,
            creatorId,
            category,
            title,
            description.Trim(),
            resolutionRules.Trim(),
            initialStatus,
            schedule,
            outcomesResult.Value,
            utcNow));
    }

    public EventStatus GetEffectiveStatus(DateTimeOffset utcNow)
    {
        return Status == EventStatus.Open && utcNow >= Schedule.AcceptUntilUtc
            ? EventStatus.AwaitingResult
            : Status;
    }

    public bool CanAcceptPredictions(DateTimeOffset utcNow)
    {
        return GetEffectiveStatus(utcNow) == EventStatus.Open;
    }

    public bool HasOutcome(OutcomeId outcomeId)
    {
        return _outcomes.Any(o => o.Id == outcomeId);
    }

    public EventOutcome? FindOutcome(OutcomeId outcomeId)
    {
        return _outcomes.FirstOrDefault(o => o.Id == outcomeId);
    }

    public Result UpdateDraft(
        EventTitle title,
        EventCategory category,
        string description,
        string resolutionRules,
        EventSchedule schedule,
        IReadOnlyCollection<OutcomeDraft>? outcomes = null,
        EventSlug? slug = null)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(schedule);

        if (Status is not (EventStatus.Draft or EventStatus.OnModeration))
        {
            return Result.Failure(DomainError.InvalidDraftState(
                "Невозможно изменить уже опубликованное, отклонённое или завершённое событие."));
        }

        if (!Enum.IsDefined(category))
        {
            return Result.Failure(DomainError.Validation("category", "Указана неизвестная категория события."));
        }

        var textValidation = ValidateTexts(description, resolutionRules);
        if (textValidation.IsFailure)
        {
            return textValidation;
        }

        if (outcomes is not null)
        {
            var outcomesResult = BuildOutcomes(Id, outcomes, _outcomes);
            if (outcomesResult.IsFailure)
            {
                return Result.Failure(outcomesResult.Error!);
            }

            _outcomes.Clear();
            _outcomes.AddRange(outcomesResult.Value);
        }

        Title = title;
        Category = category;
        Description = description.Trim();
        ResolutionRules = resolutionRules.Trim();
        Schedule = schedule;

        if (slug is not null)
        {
            Slug = slug;
        }

        return Result.Success();
    }

    public Result MoveToDraft(string? moderatorComment = null)
    {
        if (Status != EventStatus.OnModeration)
        {
            return Result.Failure(DomainError.InvalidDraftState(
                "Перевести в черновик можно только событие на модерации."));
        }

        var commentValidation = ValidateOptionalComment(moderatorComment, "moderatorComment");
        if (commentValidation.IsFailure)
        {
            return Result.Failure(commentValidation.Error!);
        }

        Status = EventStatus.Draft;
        ModeratorComment = commentValidation.Value;
        return Result.Success();
    }

    public Result Publish(DateTimeOffset utcNow)
    {
        if (Status is not (EventStatus.Draft or EventStatus.OnModeration))
        {
            return Result.Failure(DomainError.InvalidDraftState(
                "Опубликовать можно только черновик или событие на модерации."));
        }

        if (Schedule.AcceptUntilUtc <= utcNow)
        {
            return Result.Failure(DomainError.Validation(
                "acceptUntil",
                "Нельзя опубликовать событие с уже истёкшим дедлайном приёма прогнозов."));
        }

        Status = EventStatus.Open;
        ModeratorComment = null;
        RaiseDomainEvent(new EventPublishedDomainEvent(Id, Schedule.AcceptUntilUtc, utcNow.ToUniversalTime()));
        return Result.Success();
    }

    public Result Reject(string moderatorComment, DateTimeOffset utcNow)
    {
        if (Status != EventStatus.OnModeration)
        {
            return Result.Failure(DomainError.InvalidDraftState(
                "Отклонить можно только событие, находящееся на модерации."));
        }

        if (string.IsNullOrWhiteSpace(moderatorComment))
        {
            return Result.Failure(DomainError.Validation(
                "moderatorComment",
                "При отклонении события необходимо указать комментарий модератора."));
        }

        var trimmedComment = moderatorComment.Trim();
        if (trimmedComment.Length > MaxModeratorCommentLength)
        {
            return Result.Failure(DomainError.Validation(
                "moderatorComment",
                $"Комментарий модератора не должен превышать {MaxModeratorCommentLength} символов."));
        }

        ModeratorComment = trimmedComment;
        Status = EventStatus.Rejected;
        RaiseDomainEvent(new EventRejectedDomainEvent(Id, ModeratorComment, utcNow.ToUniversalTime()));
        return Result.Success();
    }

    public Result CloseAcceptance(DateTimeOffset utcNow)
    {
        if (Status == EventStatus.AwaitingResult)
        {
            return Result.Success();
        }

        if (Status != EventStatus.Open)
        {
            return Result.Failure(DomainError.InvalidDraftState(
                "Закрыть приём прогнозов можно только для открытого события."));
        }

        if (utcNow < Schedule.AcceptUntilUtc)
        {
            return Result.Failure(DomainError.Validation(
                "acceptUntil",
                "Дедлайн приёма прогнозов ещё не наступил."));
        }

        Status = EventStatus.AwaitingResult;
        RaiseDomainEvent(new EventAcceptanceClosedDomainEvent(Id, utcNow.ToUniversalTime()));
        return Result.Success();
    }

    public Result EnsureCanBeDeleted(bool hasPredictions)
    {
        if (Status != EventStatus.Draft || hasPredictions)
        {
            return Result.Failure(DomainError.InvalidDraftState(
                "Запрещено удалять опубликованное событие или черновик с существующими прогнозами."));
        }

        return Result.Success();
    }

    public Result MarkResolved(OutcomeId winningOutcomeId, DateTimeOffset utcNow)
    {
        var effectiveStatus = GetEffectiveStatus(utcNow);
        if (effectiveStatus is not (EventStatus.Open or EventStatus.AwaitingResult))
        {
            return Result.Failure(DomainError.InvalidDraftState(
                "Событие уже рассчитано, отменено или ещё не было опубликовано."));
        }

        if (!HasOutcome(winningOutcomeId))
        {
            return Result.Failure(DomainError.Validation(
                "winningOutcomeId",
                "Указанный победный исход не принадлежит данному событию."));
        }

        Status = EventStatus.Resolved;
        return Result.Success();
    }

    public Result Cancel(string reason, DateTimeOffset utcNow)
    {
        var effectiveStatus = GetEffectiveStatus(utcNow);
        if (effectiveStatus is not (EventStatus.Open or EventStatus.AwaitingResult))
        {
            return Result.Failure(DomainError.InvalidDraftState(
                "Отменить можно только открытое событие или событие в ожидании результата."));
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            return Result.Failure(DomainError.Validation("reason", "При отмене события необходимо указать причину."));
        }

        var trimmedReason = reason.Trim();
        if (trimmedReason.Length > MaxModeratorCommentLength)
        {
            return Result.Failure(DomainError.Validation(
                "reason",
                $"Причина отмены события не должна превышать {MaxModeratorCommentLength} символов."));
        }

        ModeratorComment = trimmedReason;
        Status = EventStatus.Canceled;
        RaiseDomainEvent(new EventCanceledDomainEvent(Id, ModeratorComment, utcNow.ToUniversalTime()));
        return Result.Success();
    }

    private static Result<string?> ValidateOptionalComment(string? raw, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Result<string?>.Success(null);
        }

        var trimmed = raw.Trim();
        if (trimmed.Length > MaxModeratorCommentLength)
        {
            return Result<string?>.Failure(DomainError.Validation(
                fieldName,
                $"Комментарий модератора не должен превышать {MaxModeratorCommentLength} символов."));
        }

        return Result<string?>.Success(trimmed);
    }

    private static Result ValidateTexts(string description, string resolutionRules)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(description))
        {
            errors["description"] = ["Описание события обязательно."];
        }
        else
        {
            var trimmedDescription = description.Trim();
            if (trimmedDescription.Length is < MinDescriptionLength or > MaxDescriptionLength)
            {
                errors["description"] =
                [
                    $"Описание события должно содержать от {MinDescriptionLength} до {MaxDescriptionLength} символов."
                ];
            }
        }

        if (string.IsNullOrWhiteSpace(resolutionRules))
        {
            errors["resolutionRules"] = ["Правила фиксации исхода обязательны."];
        }
        else
        {
            var trimmedRules = resolutionRules.Trim();
            if (trimmedRules.Length is < MinResolutionRulesLength or > MaxResolutionRulesLength)
            {
                errors["resolutionRules"] =
                [
                    $"Правила фиксации исхода должны содержать от {MinResolutionRulesLength} до {MaxResolutionRulesLength} символов."
                ];
            }
        }

        return errors.Count > 0
            ? Result.Failure(DomainError.Validation("Проверьте обязательные текстовые поля события.", errors))
            : Result.Success();
    }

    private static Result<List<EventOutcome>> BuildOutcomes(
        EventId eventId,
        IReadOnlyCollection<OutcomeDraft>? drafts,
        IReadOnlyCollection<EventOutcome>? existingOutcomes = null)
    {
        if (drafts is null || drafts.Count < MinimumOutcomesCount)
        {
            return Result<List<EventOutcome>>.Failure(DomainError.Validation(
                "outcomes",
                $"Событие должно содержать минимум {MinimumOutcomesCount} варианта исхода."));
        }

        var existingById = existingOutcomes?.ToDictionary(o => o.Id);
        var distinctCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var distinctSortOrders = new HashSet<short>();
        var claimedIds = new HashSet<OutcomeId>();

        foreach (var draft in drafts)
        {
            if (draft is null)
            {
                return Result<List<EventOutcome>>.Failure(DomainError.Validation(
                    "outcomes",
                    "Список исходов не может содержать пустые элементы."));
            }

            if (!distinctCodes.Add(draft.Code.Value))
            {
                return Result<List<EventOutcome>>.Failure(DomainError.Validation(
                    "outcomes",
                    $"Код исхода «{draft.Code.Value}» дублируется внутри события."));
            }

            if (!distinctSortOrders.Add(draft.SortOrder))
            {
                return Result<List<EventOutcome>>.Failure(DomainError.Validation(
                    "outcomes",
                    $"Порядок сортировки исхода «{draft.SortOrder}» дублируется внутри события."));
            }

            if (draft.ExistingId.HasValue)
            {
                var explicitId = draft.ExistingId.Value;
                if (existingById is not null && !existingById.ContainsKey(explicitId))
                {
                    return Result<List<EventOutcome>>.Failure(DomainError.Validation(
                        "outcomes",
                        $"Исход с идентификатором {explicitId} не принадлежит данному событию."));
                }

                if (!claimedIds.Add(explicitId))
                {
                    return Result<List<EventOutcome>>.Failure(DomainError.Validation(
                        "outcomes",
                        $"Идентификатор исхода {explicitId} дублируется внутри события."));
                }
            }
        }

        var built = new List<EventOutcome>(drafts.Count);
        foreach (var draft in drafts.OrderBy(d => d.SortOrder))
        {
            OutcomeId outcomeId;
            if (draft.ExistingId.HasValue)
            {
                outcomeId = draft.ExistingId.Value;
            }
            else
            {
                var matchedExisting = existingOutcomes?.FirstOrDefault(o =>
                    !claimedIds.Contains(o.Id) &&
                    string.Equals(o.Code.Value, draft.Code.Value, StringComparison.OrdinalIgnoreCase));

                if (matchedExisting is not null)
                {
                    outcomeId = matchedExisting.Id;
                    claimedIds.Add(outcomeId);
                }
                else
                {
                    outcomeId = OutcomeId.New();
                }
            }

            built.Add(new EventOutcome(outcomeId, eventId, draft.Code, draft.Title, draft.SortOrder));
        }

        return Result<List<EventOutcome>>.Success(built);
    }
}
