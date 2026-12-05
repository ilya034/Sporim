using System.Text.RegularExpressions;
using Sporim.Domain.Primitives;

namespace Sporim.Domain.Predictions;

public sealed partial record ShortCode
{
    public const int Length = 8;

    private ShortCode(string value) => Value = value;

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

    public override string ToString() => Value;

    [GeneratedRegex("^[0-9A-Za-z]+$", RegexOptions.CultureInvariant)]
    private static partial Regex Base62Regex();
}

public readonly record struct IdempotencyKey
{
    private IdempotencyKey(Guid value) => Value = value;

    public Guid Value { get; }

    public static Result<IdempotencyKey> Create(Guid value) =>
        value == Guid.Empty
            ? Result<IdempotencyKey>.Failure(DomainError.Validation("idempotencyKey", "Заголовок Idempotency-Key должен содержать непустой UUID."))
            : Result<IdempotencyKey>.Success(new IdempotencyKey(value));

    public static IdempotencyKey New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}

public readonly record struct EstimatedProbability
{
    public const short MinValue = 1;
    public const short MaxValue = 99;

    private EstimatedProbability(short value) => Value = value;

    public short Value { get; }

    public decimal AsDecimal() => Value / 100m;

    public static Result<EstimatedProbability> Create(int value) =>
        value is < MinValue or > MaxValue
            ? Result<EstimatedProbability>.Failure(DomainError.Validation(
                "estimatedProbability",
                $"Оценка вероятности должна быть в диапазоне от {MinValue} до {MaxValue}."))
            : Result<EstimatedProbability>.Success(new EstimatedProbability((short)value));

    public override string ToString() => $"{Value}%";
}

public sealed record ThesisText
{
    public const int MaxLength = 500;

    private ThesisText(string value) => Value = value;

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

    public override string ToString() => Value;
}
