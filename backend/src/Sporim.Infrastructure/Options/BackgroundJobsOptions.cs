namespace Sporim.Infrastructure.Options;

public sealed class BackgroundJobsOptions
{
    public const string SectionName = "BackgroundJobs";
    public const int DefaultOutboxPollingIntervalSeconds = 5;
    public const int DefaultOutboxBatchSize = 50;
    public const int DefaultOutboxMaxAttempts = 5;
    public const int DefaultEventClosingIntervalSeconds = 15;
    public const int DefaultEventClosingBatchSize = 100;

    public bool Enabled { get; init; } = true;
    public int OutboxPollingIntervalSeconds { get; init; } = DefaultOutboxPollingIntervalSeconds;
    public int OutboxBatchSize { get; init; } = DefaultOutboxBatchSize;
    public int OutboxMaxAttempts { get; init; } = DefaultOutboxMaxAttempts;
    public int EventClosingIntervalSeconds { get; init; } = DefaultEventClosingIntervalSeconds;
    public int EventClosingBatchSize { get; init; } = DefaultEventClosingBatchSize;

    public void Validate()
    {
        if (OutboxPollingIntervalSeconds <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(OutboxPollingIntervalSeconds),
                "BackgroundJobs:OutboxPollingIntervalSeconds должен быть положительным числом.");
        }

        if (OutboxBatchSize <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(OutboxBatchSize),
                "BackgroundJobs:OutboxBatchSize должен быть положительным числом.");
        }

        if (OutboxMaxAttempts <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(OutboxMaxAttempts),
                "BackgroundJobs:OutboxMaxAttempts должен быть положительным числом.");
        }

        if (EventClosingIntervalSeconds <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(EventClosingIntervalSeconds),
                "BackgroundJobs:EventClosingIntervalSeconds должен быть положительным числом.");
        }

        if (EventClosingBatchSize <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(EventClosingBatchSize),
                "BackgroundJobs:EventClosingBatchSize должен быть положительным числом.");
        }
    }
}
