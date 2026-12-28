using System.Text.Json;
using System.Text.Json.Serialization;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Predictions.ValueObjects;
using Sporim.Domain.Primitives;
using Sporim.Infrastructure.Persistence.Entities;

namespace Sporim.Infrastructure.Persistence.Outbox;

internal static class OutboxSerializer
{
    private static readonly IReadOnlyDictionary<string, Type> DomainEventTypes = BuildEventTypeRegistry();

    private static readonly JsonSerializerOptions SerializerOptions = CreateSerializerOptions();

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

    public static bool TryDeserialize(
        OutboxMessageEntity message,
        out IDomainEvent? domainEvent,
        out string? error)
    {
        ArgumentNullException.ThrowIfNull(message);

        domainEvent = null;
        error = null;

        if (string.IsNullOrWhiteSpace(message.Type))
        {
            error = "Outbox message type is empty.";
            return false;
        }

        if (!DomainEventTypes.TryGetValue(message.Type, out var eventType))
        {
            error = $"Unknown domain event type '{message.Type}'.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(message.PayloadJson))
        {
            error = $"Outbox message '{message.Id}' payload is empty.";
            return false;
        }

        try
        {
            var deserialized = JsonSerializer.Deserialize(message.PayloadJson, eventType, SerializerOptions);
            if (deserialized is not IDomainEvent typedEvent)
            {
                error = $"Failed to deserialize outbox message '{message.Id}' as '{eventType.FullName}'.";
                return false;
            }

            domainEvent = typedEvent;
            return true;
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException or InvalidOperationException)
        {
            error = $"JSON deserialization error for '{message.Type}': {ex.Message}";
            return false;
        }
    }

    public static IDomainEvent Deserialize(OutboxMessageEntity message)
    {
        if (TryDeserialize(message, out var domainEvent, out var error) && domainEvent is not null)
        {
            return domainEvent;
        }

        throw new InvalidOperationException(error ?? "Unable to deserialize outbox message.");
    }

    private static IReadOnlyDictionary<string, Type> BuildEventTypeRegistry()
    {
        var domainAssembly = typeof(IDomainEvent).Assembly;
        var registry = new Dictionary<string, Type>(StringComparer.Ordinal);

        foreach (var type in domainAssembly.GetTypes())
        {
            if (type is { IsClass: true, IsAbstract: false } &&
                typeof(IDomainEvent).IsAssignableFrom(type) &&
                !string.IsNullOrWhiteSpace(type.FullName))
            {
                registry[type.FullName] = type;
            }
        }

        return registry;
    }

    private static JsonSerializerOptions CreateSerializerOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };

        options.Converters.Add(new UsernameJsonConverter());
        options.Converters.Add(new DisplayNameJsonConverter());
        options.Converters.Add(new EmailAddressJsonConverter());
        options.Converters.Add(new ShortCodeJsonConverter());
        options.Converters.Add(new PointsJsonConverter());
        return options;
    }

    private static string ReadStringOrValueProperty(ref Utf8JsonReader reader, string typeName)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            return reader.GetString() ?? string.Empty;
        }

        if (reader.TokenType == JsonTokenType.StartObject)
        {
            string? value = null;
            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                {
                    return value ?? throw new JsonException($"Missing 'value' property for {typeName}.");
                }

                if (reader.TokenType == JsonTokenType.PropertyName)
                {
                    var propName = reader.GetString();
                    reader.Read();
                    if (string.Equals(propName, "value", StringComparison.OrdinalIgnoreCase))
                    {
                        value = reader.GetString();
                    }
                    else
                    {
                        reader.Skip();
                    }
                }
            }
        }

        throw new JsonException($"Unexpected token {reader.TokenType} when reading {typeName}.");
    }

    private static long ReadInt64OrValueProperty(ref Utf8JsonReader reader, string typeName)
    {
        if (reader.TokenType == JsonTokenType.Number)
        {
            return reader.GetInt64();
        }

        if (reader.TokenType == JsonTokenType.StartObject)
        {
            long? value = null;
            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                {
                    return value ?? throw new JsonException($"Missing 'value' property for {typeName}.");
                }

                if (reader.TokenType == JsonTokenType.PropertyName)
                {
                    var propName = reader.GetString();
                    reader.Read();
                    if (string.Equals(propName, "value", StringComparison.OrdinalIgnoreCase))
                    {
                        value = reader.GetInt64();
                    }
                    else
                    {
                        reader.Skip();
                    }
                }
            }
        }

        throw new JsonException($"Unexpected token {reader.TokenType} when reading {typeName}.");
    }

    private sealed class UsernameJsonConverter : JsonConverter<Username>
    {
        public override Username Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var raw = ReadStringOrValueProperty(ref reader, nameof(Username));
            var result = Username.Create(raw);
            return result.IsSuccess
                ? result.Value
                : throw new JsonException(result.Error!.Message);
        }

        public override void Write(Utf8JsonWriter writer, Username value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.Value);
        }
    }

    private sealed class DisplayNameJsonConverter : JsonConverter<DisplayName>
    {
        public override DisplayName Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var raw = ReadStringOrValueProperty(ref reader, nameof(DisplayName));
            var result = DisplayName.Create(raw);
            return result.IsSuccess
                ? result.Value
                : throw new JsonException(result.Error!.Message);
        }

        public override void Write(Utf8JsonWriter writer, DisplayName value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.Value);
        }
    }

    private sealed class EmailAddressJsonConverter : JsonConverter<EmailAddress>
    {
        public override EmailAddress Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var raw = ReadStringOrValueProperty(ref reader, nameof(EmailAddress));
            var result = EmailAddress.Create(raw);
            return result.IsSuccess
                ? result.Value
                : throw new JsonException(result.Error!.Message);
        }

        public override void Write(Utf8JsonWriter writer, EmailAddress value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.Value);
        }
    }

    private sealed class ShortCodeJsonConverter : JsonConverter<ShortCode>
    {
        public override ShortCode Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var raw = ReadStringOrValueProperty(ref reader, nameof(ShortCode));
            var result = ShortCode.Create(raw);
            return result.IsSuccess
                ? result.Value
                : throw new JsonException(result.Error!.Message);
        }

        public override void Write(Utf8JsonWriter writer, ShortCode value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.Value);
        }
    }

    private sealed class PointsJsonConverter : JsonConverter<Points>
    {
        public override Points Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var raw = ReadInt64OrValueProperty(ref reader, nameof(Points));
            var result = Points.Create(raw);
            return result.IsSuccess
                ? result.Value
                : throw new JsonException(result.Error!.Message);
        }

        public override void Write(Utf8JsonWriter writer, Points value, JsonSerializerOptions options)
        {
            writer.WriteNumberValue(value.Value);
        }
    }
}
