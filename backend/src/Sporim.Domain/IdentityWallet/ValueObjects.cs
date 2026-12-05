using System.Net.Mail;
using System.Text.RegularExpressions;
using Sporim.Domain.Primitives;

namespace Sporim.Domain.IdentityWallet;

public sealed partial record Username
{
    public const int MinLength = 3;
    public const int MaxLength = 64;

    private Username(string value) => Value = value;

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

    public override string ToString() => Value;

    [GeneratedRegex("^[a-z0-9_]+$", RegexOptions.CultureInvariant)]
    private static partial Regex UsernameRegex();
}

public sealed record DisplayName
{
    public const int MaxLength = 80;

    private DisplayName(string value) => Value = value;

    public string Value { get; }

    public static Result<DisplayName> Create(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Result<DisplayName>.Failure(DomainError.Validation("displayName", "Отображаемое имя не может быть пустым."));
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

    public override string ToString() => Value;
}

public sealed record EmailAddress
{
    public const int MaxLength = 255;

    private EmailAddress(string value) => Value = value;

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
            if (!string.Equals(parsed.Address, normalized, StringComparison.OrdinalIgnoreCase) ||
                !normalized.Contains('.', StringComparison.Ordinal))
            {
                return Result<EmailAddress>.Failure(DomainError.Validation("email", "Введите корректный адрес электронной почты."));
            }
        }
        catch (FormatException)
        {
            return Result<EmailAddress>.Failure(DomainError.Validation("email", "Введите корректный адрес электронной почты."));
        }

        return Result<EmailAddress>.Success(new EmailAddress(normalized));
    }

    public override string ToString() => Value;
}

public sealed record ExternalAuthIdentity
{
    public const int MaxExternalIdLength = 128;

    private ExternalAuthIdentity(AuthProvider provider, string externalId)
    {
        Provider = provider;
        ExternalId = externalId;
    }

    public AuthProvider Provider { get; }
    public string ExternalId { get; }

    public string CanonicalKey => $"{Provider.ToString().ToLowerInvariant()}:{ExternalId}";

    public static Result<ExternalAuthIdentity> Create(AuthProvider provider, string? externalId)
    {
        if (string.IsNullOrWhiteSpace(externalId))
        {
            return Result<ExternalAuthIdentity>.Failure(DomainError.Validation("externalId", "Внешний идентификатор авторизации обязателен."));
        }

        var trimmed = externalId.Trim();
        if (trimmed.Length > MaxExternalIdLength)
        {
            return Result<ExternalAuthIdentity>.Failure(DomainError.Validation(
                "externalId",
                $"Внешний идентификатор не должен превышать {MaxExternalIdLength} символов."));
        }

        return Result<ExternalAuthIdentity>.Success(new ExternalAuthIdentity(provider, trimmed));
    }
}

public sealed record NotificationSettings(bool MarketAndResultNotificationsEnabled = true)
{
    public static NotificationSettings Default => new(MarketAndResultNotificationsEnabled: true);
}

public readonly record struct Points : IComparable<Points>
{
    private Points(long value) => Value = value;

    public long Value { get; }

    public static Points Zero => new(0);

    public bool IsZero => Value == 0;

    public static Result<Points> Create(long value, string fieldName = "stake") =>
        value < 0
            ? Result<Points>.Failure(DomainError.Validation(fieldName, "Количество баллов не может быть отрицательным."))
            : Result<Points>.Success(new Points(value));

    public static Points FromTrusted(long value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        return new Points(value);
    }

    public Points Add(Points other) => new(checked(Value + other.Value));

    public Result<Points> Subtract(Points other) =>
        other.Value > Value
            ? Result<Points>.Failure(DomainError.InsufficientBalance())
            : Result<Points>.Success(new Points(Value - other.Value));

    public int CompareTo(Points other) => Value.CompareTo(other.Value);

    public static bool operator <(Points left, Points right) => left.Value < right.Value;
    public static bool operator >(Points left, Points right) => left.Value > right.Value;
    public static bool operator <=(Points left, Points right) => left.Value <= right.Value;
    public static bool operator >=(Points left, Points right) => left.Value >= right.Value;

    public override string ToString() => Value.ToString();
}

public readonly record struct PointsDelta
{
    private PointsDelta(long value) => Value = value;

    public long Value { get; }

    public static Result<PointsDelta> Create(long value) =>
        value == 0
            ? Result<PointsDelta>.Failure(DomainError.Validation("amountDelta", "Сумма проводки не может быть равна нулю."))
            : Result<PointsDelta>.Success(new PointsDelta(value));

    public static PointsDelta Credit(Points amount)
    {
        if (amount.IsZero)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Сумма кредитовой проводки должна быть положительной.");
        }

        return new PointsDelta(amount.Value);
    }

    public static PointsDelta Debit(Points amount)
    {
        if (amount.IsZero)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Сумма дебетовой проводки должна быть положительной.");
        }

        return new PointsDelta(checked(-amount.Value));
    }

    public override string ToString() => Value.ToString();
}

public sealed record LedgerReference
{
    private LedgerReference(LedgerReferenceType type, Guid referenceId)
    {
        Type = type;
        ReferenceId = referenceId;
    }

    public LedgerReferenceType Type { get; }
    public Guid ReferenceId { get; }

    public static Result<LedgerReference> Create(LedgerReferenceType type, Guid referenceId) =>
        referenceId == Guid.Empty
            ? Result<LedgerReference>.Failure(DomainError.Validation("referenceId", "Идентификатор связанной сущности проводки не может быть пустым."))
            : Result<LedgerReference>.Success(new LedgerReference(type, referenceId));

    public static LedgerReference ForSystem(UserId userId) => new(LedgerReferenceType.System, userId.Value);
    public static LedgerReference ForPrediction(PredictionId predictionId) => new(LedgerReferenceType.Prediction, predictionId.Value);
    public static LedgerReference ForEvent(EventId eventId) => new(LedgerReferenceType.Event, eventId.Value);
}
