namespace Shared.Infrastructure.Idempotency;

public sealed class ProcessedEvent
{
    public Guid EventId { get; init; }
    public required string EventType { get; init; }
    public DateTimeOffset ProcessedAt { get; init; }

    public static ProcessedEvent Create(Guid eventId, string eventType) =>
        new()
        {
            EventId = eventId,
            EventType = eventType,
            ProcessedAt = DateTimeOffset.UtcNow
        };
}
