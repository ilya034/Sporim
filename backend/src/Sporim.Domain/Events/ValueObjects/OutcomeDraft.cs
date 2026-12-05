using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Events.ValueObjects;

public sealed record OutcomeDraft
{
    public const int MaxTitleLength = 255;

    private OutcomeDraft(OutcomeCode code, string title, short sortOrder)
    {
        Code = code;
        Title = title;
        SortOrder = sortOrder;
    }

    public OutcomeCode Code { get; }
    public string Title { get; }
    public short SortOrder { get; }

    public static Result<OutcomeDraft> Create(OutcomeCode code, string? title, short sortOrder)
    {
        ArgumentNullException.ThrowIfNull(code);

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

        return Result<OutcomeDraft>.Success(new OutcomeDraft(code, normalizedTitle, sortOrder));
    }
}
