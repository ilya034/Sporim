using System.Text;

namespace Sporim.Infrastructure.Options;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public const string DefaultIssuer = "sporim.api";
    public const string DefaultAudience = "sporim.client";
    public const int DefaultAccessTokenLifetimeMinutes = 60 * 24 * 7; // 7 days
    public const int MinSigningKeyBytes = 32;

    public string Issuer { get; init; } = DefaultIssuer;
    public string Audience { get; init; } = DefaultAudience;
    public string SigningKey { get; init; } = string.Empty;
    public int AccessTokenLifetimeMinutes { get; init; } = DefaultAccessTokenLifetimeMinutes;

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Issuer))
        {
            throw new InvalidOperationException("Jwt:Issuer не может быть пустым.");
        }

        if (string.IsNullOrWhiteSpace(Audience))
        {
            throw new InvalidOperationException("Jwt:Audience не может быть пустым.");
        }

        if (string.IsNullOrWhiteSpace(SigningKey) || Encoding.UTF8.GetByteCount(SigningKey) < MinSigningKeyBytes)
        {
            throw new InvalidOperationException(
                $"Jwt:SigningKey должен быть не короче {MinSigningKeyBytes} байт (UTF-8) для алгоритма HS256.");
        }

        if (AccessTokenLifetimeMinutes <= 0)
        {
            throw new InvalidOperationException("Jwt:AccessTokenLifetimeMinutes должен быть положительным числом.");
        }
    }
}
