namespace Shared.Contracts.Common;

public sealed record EventEnvelope<TPayload>(
    Guid EventId,
    string EventType,
    int Version,
    DateTimeOffset OccurredAt,
    TPayload Payload,
    EventMetadata Metadata)
{
    public static EventEnvelope<TPayload> Create(
        string eventType,
        TPayload payload,
        string correlationId,
        string sourceService,
        int version = 1) =>
        new(
            Guid.NewGuid(),
            eventType,
            version,
            DateTimeOffset.UtcNow,
            payload,
            new EventMetadata(correlationId, sourceService));
}

public sealed record EventMetadata(string CorrelationId, string SourceService);
