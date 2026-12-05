using System.Text.RegularExpressions;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.IdentityWallet.ValueObjects;

public sealed partial record Username
{
    public const int MinLength = 3;
    public const int MaxLength = 64;

    private Username(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Result<Username> Create(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Result<Username>.Failure(DomainError.Validation("username", "Имя пользователя обязательно."));
        }

        var normalized = raw.Trim().ToLowerInvariant();
        if (normalized.Length is < MinLength or > MaxLength)
        {
            return Result<Username>.Failure(DomainError.Validation(
                "username",
                $"Имя пользователя должно содержать от {MinLength} до {MaxLength} символов."));
        }

        if (!UsernameRegex().IsMatch(normalized))
        {
            return Result<Username>.Failure(DomainError.Validation(
                "username",
                "Имя пользователя может содержать только латинские буквы, цифры и символ «_»."));
        }

        return Result<Username>.Success(new Username(normalized));
    }

    public override string ToString()
    {
        return Value;
    }

    [GeneratedRegex("^[a-z0-9_]+$", RegexOptions.CultureInvariant)]
    private static partial Regex UsernameRegex();
}
