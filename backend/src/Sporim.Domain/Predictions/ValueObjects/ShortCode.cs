using System.Text.RegularExpressions;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Predictions.ValueObjects;

public sealed partial record ShortCode
{
    public const int Length = 8;

    private ShortCode(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Result<ShortCode> Create(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Result<ShortCode>.Failure(DomainError.Validation("shortCode", "Пруф-код не может быть пустым."));
        }

        var trimmed = raw.Trim();
        if (trimmed.Length != Length || !Base62Regex().IsMatch(trimmed))
        {
            return Result<ShortCode>.Failure(DomainError.Validation(
                "shortCode",
                $"Пруф-код должен состоять ровно из {Length} Base62-символов [0-9A-Za-z]."));
        }

        return Result<ShortCode>.Success(new ShortCode(trimmed));
    }

    public override string ToString()
    {
        return Value;
    }

    [GeneratedRegex("^[0-9A-Za-z]+$", RegexOptions.CultureInvariant)]
    private static partial Regex Base62Regex();
}
