using KafkaFlow.Producers;
using Shared.Infrastructure.Outbox;

namespace Shared.Messaging.Producing;

/// <summary>
/// Adapts the generic <see cref="IEventPublisher"/> (used by the Outbox publisher)
/// to a named KafkaFlow producer. The payload is already-serialized JSON (the exact
/// envelope bytes stored in outbox_messages), so it's sent raw to preserve what was
/// persisted transactionally alongside the business effect. The JsonCoreSerializer
/// producer middleware serializes the string as a JSON value, matching what the
/// consumer's JsonCoreDeserializer expects on the other side.
/// </summary>
public sealed class KafkaFlowEventPublisher(IProducerAccessor producerAccessor) : IEventPublisher
{
    public const string ProducerName = "saga-outbox-producer";

    public async Task PublishAsync(string topic, string partitionKey, string payloadJson, CancellationToken ct)
    {
        var producer = producerAccessor.GetProducer(ProducerName);

        await producer.ProduceAsync(topic, partitionKey, payloadJson, headers: null);
    }
}
