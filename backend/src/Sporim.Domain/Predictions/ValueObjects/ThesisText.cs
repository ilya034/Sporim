using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Predictions.ValueObjects;

public sealed record ThesisText
{
    public const int MaxLength = 500;

    private ThesisText(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Result<ThesisText?> CreateOptional(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Result<ThesisText?>.Success(null);
        }

        var trimmed = raw.Trim();
        if (trimmed.Length > MaxLength)
        {
            return Result<ThesisText?>.Failure(DomainError.Validation(
                "thesis",
                $"Аргумент прогноза не должен превышать {MaxLength} символов."));
        }

        return Result<ThesisText?>.Success(new ThesisText(trimmed));
    }

    public override string ToString()
    {
        return Value;
    }
}
