using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sporim.Application.Abstractions.Data;
using Sporim.Application.Abstractions.Messaging;
using Sporim.Domain.Primitives;
using Sporim.Infrastructure.Options;
using Sporim.Infrastructure.Persistence.Outbox;

namespace Sporim.Infrastructure.Services;

public interface IOutboxProcessor
{
    Task<int> ProcessPendingBatchAsync(CancellationToken cancellationToken = default);
}

internal sealed class OutboxProcessor(
    IOutboxMessageRepository outboxMessageRepository,
    IUnitOfWork unitOfWork,
    IServiceProvider serviceProvider,
    IDateTimeProvider dateTimeProvider,
    BackgroundJobsOptions options,
    ILogger<OutboxProcessor> logger) : IOutboxProcessor
{
    public async Task<int> ProcessPendingBatchAsync(CancellationToken cancellationToken = default)
    {
        var batch = await outboxMessageRepository.GetPendingBatchAsync(
            options.OutboxBatchSize,
            options.OutboxMaxAttempts,
            cancellationToken);

        if (batch.Count == 0)
        {
            return 0;
        }

        var processedCount = 0;

        foreach (var message in batch)
        {
            if (!OutboxSerializer.TryDeserialize(message, out var domainEvent, out var error) || domainEvent is null)
            {
                logger.LogWarning(
                    "Failed to deserialize outbox message {MessageId} of type {MessageType} (attempt {Attempt}/{MaxAttempts}): {Error}",
                    message.Id,
                    message.Type,
                    message.Attempts + 1,
                    options.OutboxMaxAttempts,
                    error);

                await outboxMessageRepository.MarkFailedAsync(
                    message.Id,
                    error ?? "Deserialization failed.",
                    cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                continue;
            }

            try
            {
                await DispatchAsync(domainEvent, cancellationToken);
                await outboxMessageRepository.MarkProcessedAsync(
                    message.Id,
                    dateTimeProvider.UtcNow,
                    cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                processedCount++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                var actualException = ex is TargetInvocationException { InnerException: { } inner }
                    ? inner
                    : ex;

                logger.LogError(
                    actualException,
                    "Error dispatching outbox message {MessageId} of type {MessageType} (attempt {Attempt}/{MaxAttempts})",
                    message.Id,
                    message.Type,
                    message.Attempts + 1,
                    options.OutboxMaxAttempts);

                await outboxMessageRepository.MarkFailedAsync(
                    message.Id,
                    actualException.Message,
                    cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
        }

        return processedCount;
    }

    private async Task DispatchAsync(IDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        var eventType = domainEvent.GetType();
        var handlerInterfaceType = typeof(IDomainEventHandler<>).MakeGenericType(eventType);
        var handlers = serviceProvider.GetServices(handlerInterfaceType);

        var handleMethod = handlerInterfaceType.GetMethod(nameof(IDomainEventHandler<IDomainEvent>.HandleAsync))
            ?? throw new InvalidOperationException(
                $"Method HandleAsync was not found on '{handlerInterfaceType.FullName}'.");

        foreach (var handler in handlers)
        {
            if (handler is null)
            {
                continue;
            }

            var task = (Task?)handleMethod.Invoke(handler, [domainEvent, cancellationToken]);
            if (task is not null)
            {
                await task.ConfigureAwait(false);
            }
        }
    }
}
