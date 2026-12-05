using System.Text.RegularExpressions;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Events.ValueObjects;

public sealed partial record OutcomeCode
{
    public const int MaxLength = 32;

    private OutcomeCode(string value)
    {
        Value = value;
    }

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

    public override string ToString()
    {
        return Value;
    }

    [GeneratedRegex("^[A-Z0-9_-]+$", RegexOptions.CultureInvariant)]
    private static partial Regex OutcomeCodeRegex();
}
