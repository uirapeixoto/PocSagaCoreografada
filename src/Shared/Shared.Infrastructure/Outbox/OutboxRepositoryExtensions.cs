using System.Text.Json;
using Shared.Contracts.Common;

namespace Shared.Infrastructure.Outbox;

public static class OutboxRepositoryExtensions
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Wraps a payload in the standard envelope and enqueues it on the outbox, using
    /// <paramref name="partitionKey"/> (orderId, per docs/poc-saga-coreografada-kafka-dotnet.md §3)
    /// so all events of a saga land in the same Kafka partition and stay ordered.
    /// </summary>
    public static void Enqueue<TPayload>(
        this IOutboxRepository repository,
        string topic,
        string eventType,
        TPayload payload,
        string correlationId,
        string sourceService,
        string partitionKey)
    {
        var envelope = EventEnvelope<TPayload>.Create(eventType, payload, correlationId, sourceService);
        var json = JsonSerializer.Serialize(envelope, SerializerOptions);

        repository.Add(OutboxMessage.Create(envelope.EventId, topic, eventType, partitionKey, json));
    }
}
