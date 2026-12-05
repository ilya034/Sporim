using System.Text;
using System.Text.RegularExpressions;
using Sporim.Domain.Primitives;

namespace Sporim.Domain.Events;

public sealed partial record EventSlug
{
    public const int MaxLength = 160;

    private static readonly Dictionary<char, string> CyrillicMap = new()
    {
        ['а'] = "a",
        ['б'] = "b",
        ['в'] = "v",
        ['г'] = "g",
        ['д'] = "d",
        ['е'] = "e",
        ['ё'] = "e",
        ['ж'] = "zh",
        ['з'] = "z",
        ['и'] = "i",
        ['й'] = "y",
        ['к'] = "k",
        ['л'] = "l",
        ['м'] = "m",
        ['н'] = "n",
        ['о'] = "o",
        ['п'] = "p",
        ['р'] = "r",
        ['с'] = "s",
        ['т'] = "t",
        ['у'] = "u",
        ['ф'] = "f",
        ['х'] = "h",
        ['ц'] = "ts",
        ['ч'] = "ch",
        ['ш'] = "sh",
        ['щ'] = "sch",
        ['ъ'] = "",
        ['ы'] = "y",
        ['ь'] = "",
        ['э'] = "e",
        ['ю'] = "yu",
        ['я'] = "ya"
    };

    private EventSlug(string value) => Value = value;

    public string Value { get; }

    public static Result<EventSlug> Create(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Result<EventSlug>.Failure(DomainError.Validation("slug", "Slug события не может быть пустым."));
        }

        var normalized = raw.Trim().ToLowerInvariant();
        if (normalized.Length > MaxLength)
        {
            return Result<EventSlug>.Failure(DomainError.Validation(
                "slug",
                $"Slug события не должен превышать {MaxLength} символов."));
        }

        if (!SlugRegex().IsMatch(normalized))
        {
            return Result<EventSlug>.Failure(DomainError.Validation(
                "slug",
                "Slug события должен быть в формате kebab-case (строчные латинские буквы, цифры и дефисы)."));
        }

        return Result<EventSlug>.Success(new EventSlug(normalized));
    }

    public static Result<EventSlug> FromTitle(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return Result<EventSlug>.Failure(DomainError.Validation("slug", "Невозможно сформировать slug из пустого заголовка."));
        }

        var builder = new StringBuilder(title.Length);
        var previousDash = false;

        foreach (var ch in title.Trim().ToLowerInvariant())
        {
            if (CyrillicMap.TryGetValue(ch, out var transliterated))
            {
                if (transliterated.Length > 0)
                {
                    builder.Append(transliterated);
                    previousDash = false;
                }
            }
            else if (ch is >= 'a' and <= 'z' or >= '0' and <= '9')
            {
                builder.Append(ch);
                previousDash = false;
            }
            else if (!previousDash && builder.Length > 0)
            {
                builder.Append('-');
                previousDash = true;
            }
        }

        var slug = builder.ToString().Trim('-');
        if (slug.Length > MaxLength)
        {
            slug = slug[..MaxLength].TrimEnd('-');
        }

        return Create(slug);
    }

    public override string ToString() => Value;

    [GeneratedRegex("^[a-z0-9]+(?:-[a-z0-9]+)*$", RegexOptions.CultureInvariant)]
    private static partial Regex SlugRegex();
}

public sealed record EventTitle
{
    public const int MinLength = 10;
    public const int MaxLength = 255;

    private EventTitle(string value) => Value = value;

    public string Value { get; }

    public static Result<EventTitle> Create(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Result<EventTitle>.Failure(DomainError.Validation("title", "Название события обязательно."));
        }

        var normalized = raw.Trim();
        if (normalized.Length is < MinLength or > MaxLength)
        {
            return Result<EventTitle>.Failure(DomainError.Validation(
                "title",
                $"Название события должно содержать от {MinLength} до {MaxLength} символов."));
        }

        return Result<EventTitle>.Success(new EventTitle(normalized));
    }

    public override string ToString() => Value;
}

public sealed record EventSchedule
{
    private EventSchedule(DateTimeOffset eventDateUtc, DateTimeOffset acceptUntilUtc)
    {
        EventDateUtc = eventDateUtc.ToUniversalTime();
        AcceptUntilUtc = acceptUntilUtc.ToUniversalTime();
    }

    public DateTimeOffset EventDateUtc { get; }
    public DateTimeOffset AcceptUntilUtc { get; }

    public static Result<EventSchedule> Create(DateTimeOffset eventDateUtc, DateTimeOffset acceptUntilUtc)
    {
        if (acceptUntilUtc > eventDateUtc)
        {
            return Result<EventSchedule>.Failure(DomainError.Validation(
                "acceptUntil",
                "Дедлайн приёма прогнозов (acceptUntil) не может быть позже даты события (eventDate)."));
        }

        return Result<EventSchedule>.Success(new EventSchedule(eventDateUtc, acceptUntilUtc));
    }
}

public sealed partial record OutcomeCode
{
    public const int MaxLength = 32;

    private OutcomeCode(string value) => Value = value;

    public string Value { get; }

    public static Result<OutcomeCode> Create(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Result<OutcomeCode>.Failure(DomainError.Validation("outcomes", "Код исхода не может быть пустым."));
        }

        var normalized = raw.Trim().ToUpperInvariant();
        if (normalized.Length > MaxLength)
        {
            return Result<OutcomeCode>.Failure(DomainError.Validation(
                "outcomes",
                $"Код исхода не должен превышать {MaxLength} символов."));
        }

        if (!OutcomeCodeRegex().IsMatch(normalized))
        {
            return Result<OutcomeCode>.Failure(DomainError.Validation(
                "outcomes",
                "Код исхода может содержать только латинские буквы, цифры, дефис и подчёркивание."));
        }

        return Result<OutcomeCode>.Success(new OutcomeCode(normalized));
    }

    public override string ToString() => Value;

    [GeneratedRegex("^[A-Z0-9_-]+$", RegexOptions.CultureInvariant)]
    private static partial Regex OutcomeCodeRegex();
}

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
