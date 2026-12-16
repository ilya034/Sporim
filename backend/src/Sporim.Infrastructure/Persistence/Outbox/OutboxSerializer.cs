using System.Text.Json;
using Sporim.Domain.Primitives;
using Sporim.Infrastructure.Persistence.Entities;

namespace Sporim.Infrastructure.Persistence.Outbox;

internal static class OutboxSerializer
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static OutboxMessageEntity ToOutboxMessage(IDomainEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        var eventType = domainEvent.GetType();
        var payloadJson = JsonSerializer.Serialize(domainEvent, eventType, SerializerOptions);

        return new OutboxMessageEntity
        {
            Id = domainEvent.DomainEventId,
            Type = eventType.FullName ?? eventType.Name,
            PayloadJson = payloadJson,
            OccurredAtUtc = domainEvent.OccurredAtUtc.ToUniversalTime(),
            ProcessedAtUtc = null,
            Attempts = 0,
            LastError = null
        };
    }
}
