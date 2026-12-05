using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Events.ValueObjects;

public sealed record EventTitle
{
    public const int MinLength = 10;
    public const int MaxLength = 255;

    private EventTitle(string value)
    {
        Value = value;
    }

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

    public override string ToString()
    {
        return Value;
    }
}
