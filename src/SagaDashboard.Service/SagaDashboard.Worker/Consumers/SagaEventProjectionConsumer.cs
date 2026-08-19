using System.Text.Json;
using KafkaFlow;
using SagaDashboard.Infrastructure.Persistence;

namespace SagaDashboard.Worker.Consumers;

/// <summary>
/// Generic projector: every payload in this saga carries OrderId as its first field
/// (see docs/API-CONTRACTS.md §1), so this handler only needs the envelope's common
/// fields plus a best-effort OrderId extraction — it never interprets business meaning.
/// One instance is registered per subscribed topic (see Program.cs), since KafkaFlow
/// keys handler registration by topic, not by payload type.
/// </summary>
public sealed class SagaEventProjectionConsumer(SagaProjectionRepository repository) : IMessageHandler<string>
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public async Task Handle(IMessageContext context, string message)
    {
        using var document = JsonDocument.Parse(message);
        var root = document.RootElement;

        var eventType = root.GetProperty("eventType").GetString()!;
        var occurredAt = root.GetProperty("occurredAt").GetDateTimeOffset();
        var payload = root.GetProperty("payload");
        var orderId = payload.GetProperty("orderId").GetGuid();
        var metadata = root.GetProperty("metadata");
        var correlationId = metadata.GetProperty("correlationId").GetString()!;
        var sourceService = metadata.GetProperty("sourceService").GetString()!;

        await repository.ApplyEventAsync(correlationId, orderId, eventType, occurredAt, sourceService, context.ConsumerContext.WorkerStopped);

        context.ConsumerContext.Complete();
    }
}
