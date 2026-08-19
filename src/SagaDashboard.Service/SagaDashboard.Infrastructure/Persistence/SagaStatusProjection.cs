namespace SagaDashboard.Infrastructure.Persistence;

/// <summary>
/// Read-only projection of one saga's status, keyed by CorrelationId. See docs/SDD.md §3.5.
/// This service never publishes anything and never decides business outcomes — it only
/// materializes what the other 4 services' events say happened.
/// </summary>
public sealed class SagaStatusProjection
{
    public string CorrelationId { get; private set; } = default!;
    public Guid OrderId { get; private set; }
    public string CurrentStep { get; private set; } = default!;
    public string Status { get; private set; } = default!;
    public string EventsTimelineJson { get; private set; } = "[]";
    public DateTimeOffset UpdatedAt { get; private set; }

    private SagaStatusProjection() { }

    public static SagaStatusProjection Create(string correlationId, Guid orderId, string eventType, string timelineJson) =>
        new()
        {
            CorrelationId = correlationId,
            OrderId = orderId,
            CurrentStep = eventType,
            Status = ResolveStatus(eventType),
            EventsTimelineJson = timelineJson,
            UpdatedAt = DateTimeOffset.UtcNow
        };

    public void Apply(string eventType, string timelineJson)
    {
        CurrentStep = eventType;
        Status = ResolveStatus(eventType);
        EventsTimelineJson = timelineJson;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    private static string ResolveStatus(string eventType) => eventType switch
    {
        "OrderCancelled" => "Cancelled",
        "ShipmentScheduled" => "Completed",
        "StockRejected" or "PaymentFailed" or "ShipmentFailed" or "PaymentRefunded" => "Compensating",
        _ => "InProgress"
    };
}
