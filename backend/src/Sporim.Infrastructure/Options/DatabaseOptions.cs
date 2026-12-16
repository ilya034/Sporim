namespace Sporim.Infrastructure.Options;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";
    public const string DefaultConnectionStringName = "DefaultConnection";
    public const int DefaultMaxRetryCount = 3;
    public const int DefaultMaxRetryDelaySeconds = 5;
    public const int DefaultCommandTimeoutSeconds = 30;

    public string? ConnectionString { get; init; }
    public int MaxRetryCount { get; init; } = DefaultMaxRetryCount;
    public int MaxRetryDelaySeconds { get; init; } = DefaultMaxRetryDelaySeconds;
    public int CommandTimeoutSeconds { get; init; } = DefaultCommandTimeoutSeconds;
    public bool EnableDetailedErrors { get; init; }
    public bool EnableSensitiveDataLogging { get; init; }

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
        {
            throw new ArgumentException("Строка подключения PostgreSQL обязательна.", nameof(ConnectionString));
        }

        if (MaxRetryCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(MaxRetryCount), "MaxRetryCount не может быть отрицательным.");
        }

        if (MaxRetryCount > 0 && MaxRetryDelaySeconds < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MaxRetryDelaySeconds),
                "MaxRetryDelaySeconds должен быть не меньше 1 секунды при включённых повторах.");
        }

        if (CommandTimeoutSeconds < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(CommandTimeoutSeconds),
                "CommandTimeoutSeconds должен быть не меньше 1 секунды.");
        }
    }
}
