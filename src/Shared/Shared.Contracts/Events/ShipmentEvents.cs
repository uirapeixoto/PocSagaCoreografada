namespace Shared.Contracts.Events;

public sealed record ShipmentScheduledPayload(
    Guid OrderId,
    Guid ShipmentId,
    DateOnly EstimatedDeliveryDate);

public sealed record ShipmentFailedPayload(
    Guid OrderId,
    string FailureReason);
