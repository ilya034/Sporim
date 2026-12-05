using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Events.ValueObjects;

public sealed record OutcomeDraft
{
    public const int MaxTitleLength = 255;

    private OutcomeDraft(OutcomeCode code, string title, short sortOrder, OutcomeId? existingId)
    {
        Code = code;
        Title = title;
        SortOrder = sortOrder;
        ExistingId = existingId;
    }

    public OutcomeCode Code { get; }
    public string Title { get; }
    public short SortOrder { get; }
    public OutcomeId? ExistingId { get; }

    public static Result<OutcomeDraft> Create(
        OutcomeCode code,
        string? title,
        short sortOrder,
        OutcomeId? existingId = null)
    {
        ArgumentNullException.ThrowIfNull(code);

        if (existingId.HasValue && existingId.Value.IsEmpty)
        {
            return Result<OutcomeDraft>.Failure(DomainError.Validation(
                "outcomes",
                "Идентификатор исхода не может быть пустым."));
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            return Result<OutcomeDraft>.Failure(DomainError.Validation("outcomes", "Название исхода обязательно."));
        }

        var normalizedTitle = title.Trim();
        if (normalizedTitle.Length > MaxTitleLength)
        {
            return Result<OutcomeDraft>.Failure(DomainError.Validation(
                "outcomes",
                $"Название исхода не должно превышать {MaxTitleLength} символов."));
        }

        if (sortOrder < 1)
        {
            return Result<OutcomeDraft>.Failure(DomainError.Validation(
                "outcomes",
                "Порядок сортировки исхода должен быть не меньше 1."));
        }

        return Result<OutcomeDraft>.Success(new OutcomeDraft(code, normalizedTitle, sortOrder, existingId));
    }
}
