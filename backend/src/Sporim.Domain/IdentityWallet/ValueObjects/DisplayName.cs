using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.IdentityWallet.ValueObjects;

public sealed record DisplayName
{
    public const int MaxLength = 80;

    private DisplayName(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Result<DisplayName> Create(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Result<DisplayName>.Failure(DomainError.Validation("displayName",
                "Отображаемое имя не может быть пустым."));
        }

        var normalized = raw.Trim();
        if (normalized.Length > MaxLength)
        {
            return Result<DisplayName>.Failure(DomainError.Validation(
                "displayName",
                $"Отображаемое имя не должно превышать {MaxLength} символов."));
        }

        return Result<DisplayName>.Success(new DisplayName(normalized));
    }

    public override string ToString()
    {
        return Value;
    }
}
