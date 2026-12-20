namespace Sporim.Infrastructure.Options;

public sealed class EmailOtpOptions
{
    public const string SectionName = "EmailOtp";
    public const int DefaultCooldownSeconds = 60;
    public const int DefaultCodeLifetimeSeconds = 600;

    public int CooldownSeconds { get; init; } = DefaultCooldownSeconds;
    public int CodeLifetimeSeconds { get; init; } = DefaultCodeLifetimeSeconds;

    /// <summary>
    /// Optional fixed OTP code for local development and manual testing (e.g. "482910").
    /// When null or empty, a cryptographically random 6-digit code is generated.
    /// </summary>
    public string? DevFixedCode { get; init; }

    public void Validate()
    {
        if (CooldownSeconds < 0)
        {
            throw new InvalidOperationException("EmailOtp:CooldownSeconds не может быть отрицательным.");
        }

        if (CodeLifetimeSeconds <= 0)
        {
            throw new InvalidOperationException("EmailOtp:CodeLifetimeSeconds должен быть положительным числом.");
        }
    }
}
