using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Resolution.ValueObjects;

public sealed record FactSummary
{
    public const int MinLength = 5;
    public const int MaxLength = 2000;

    private FactSummary(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Result<FactSummary> Create(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Result<FactSummary>.Failure(DomainError.Validation(
                "factSummary",
                $"Описание свершившегося факта должно содержать минимум {MinLength} символов."));
        }

        var normalized = raw.Trim();
        if (normalized.Length is < MinLength or > MaxLength)
        {
            return Result<FactSummary>.Failure(DomainError.Validation(
                "factSummary",
                $"Описание свершившегося факта должно содержать от {MinLength} до {MaxLength} символов."));
        }

        return Result<FactSummary>.Success(new FactSummary(normalized));
    }

    public override string ToString()
    {
        return Value;
    }
}
