using Shipping.Domain.Enums;

namespace Shipping.Domain.Aggregates;

/// <summary>Shipment aggregate — one per order. See docs/SDD.md §3.4.</summary>
public sealed class Shipment
{
    public Guid ShipmentId { get; private init; }
    public Guid OrderId { get; private init; }
    public ShipmentStatus Status { get; private init; }
    public DateOnly? EstimatedDeliveryDate { get; private init; }
    public string? FailureReason { get; private init; }
    public string CorrelationId { get; private init; } = default!;
    public DateTimeOffset CreatedAt { get; private init; }

    private Shipment() { }

    public static Shipment CreateScheduled(Guid orderId, DateOnly estimatedDeliveryDate, string correlationId) =>
        new()
        {
            ShipmentId = Guid.NewGuid(),
            OrderId = orderId,
            Status = ShipmentStatus.Scheduled,
            EstimatedDeliveryDate = estimatedDeliveryDate,
            CorrelationId = correlationId,
            CreatedAt = DateTimeOffset.UtcNow
        };

    public static Shipment CreateFailed(Guid orderId, string reason, string correlationId) =>
        new()
        {
            ShipmentId = Guid.NewGuid(),
            OrderId = orderId,
            Status = ShipmentStatus.Failed,
            FailureReason = reason,
            CorrelationId = correlationId,
            CreatedAt = DateTimeOffset.UtcNow
        };
}
