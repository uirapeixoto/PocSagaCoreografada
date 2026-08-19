namespace Shared.Infrastructure.Outbox;

public sealed class OutboxMessage
{
    public Guid Id { get; init; }
    public Guid EventId { get; init; }
    public required string Topic { get; init; }
    public required string EventType { get; init; }
    public required string PartitionKey { get; init; }
    public required string Payload { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? PublishedAt { get; set; }
    public int AttemptCount { get; set; }
    public string? LastError { get; set; }

    public static OutboxMessage Create(
        Guid eventId,
        string topic,
        string eventType,
        string partitionKey,
        string payloadJson) =>
        new()
        {
            Id = Guid.NewGuid(),
            EventId = eventId,
            Topic = topic,
            EventType = eventType,
            PartitionKey = partitionKey,
            Payload = payloadJson,
            CreatedAt = DateTimeOffset.UtcNow
        };
}
