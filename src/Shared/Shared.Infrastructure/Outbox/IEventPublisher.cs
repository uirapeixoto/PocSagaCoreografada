namespace Shared.Infrastructure.Outbox;

public interface IEventPublisher
{
    Task PublishAsync(string topic, string partitionKey, string payloadJson, CancellationToken ct);
}
