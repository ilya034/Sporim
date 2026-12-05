using System.Net.Mail;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.IdentityWallet.ValueObjects;

public sealed record EmailAddress
{
    public const int MaxLength = 255;

    private EmailAddress(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Result<EmailAddress> Create(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Result<EmailAddress>.Failure(DomainError.Validation("email", "Введите адрес электронной почты."));
        }

        var normalized = raw.Trim().ToLowerInvariant();
        if (normalized.Length > MaxLength)
        {
            return Result<EmailAddress>.Failure(DomainError.Validation(
                "email",
                $"Адрес электронной почты не должен превышать {MaxLength} символов."));
        }

        try
        {
            var parsed = new MailAddress(normalized);
            var host = parsed.Host;
            if (!string.Equals(parsed.Address, normalized, StringComparison.OrdinalIgnoreCase) ||
                !host.Contains('.', StringComparison.Ordinal) ||
                host.StartsWith('.') ||
                host.EndsWith('.') ||
                host.Contains("..", StringComparison.Ordinal))
            {
                return Result<EmailAddress>.Failure(DomainError.Validation("email",
                    "Введите корректный адрес электронной почты."));
            }
        }
        catch (FormatException)
        {
            return Result<EmailAddress>.Failure(DomainError.Validation("email",
                "Введите корректный адрес электронной почты."));
        }

        return Result<EmailAddress>.Success(new EmailAddress(normalized));
    }

    public override string ToString()
    {
        return Value;
    }
}
