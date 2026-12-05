using System.Text;
using System.Text.RegularExpressions;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Events.ValueObjects;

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

    private EventSlug(string value)
    {
        Value = value;
    }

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
            return Result<EventSlug>.Failure(DomainError.Validation("slug",
                "Невозможно сформировать slug из пустого заголовка."));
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

    public override string ToString()
    {
        return Value;
    }

    [GeneratedRegex("^[a-z0-9]+(?:-[a-z0-9]+)*$", RegexOptions.CultureInvariant)]
    private static partial Regex SlugRegex();
}
