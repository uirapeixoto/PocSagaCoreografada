namespace Shared.Contracts.Events;

public sealed record PaymentApprovedPayload(
    Guid OrderId,
    Guid PaymentId,
    decimal Amount,
    string GatewayTransactionId,
    IReadOnlyList<OrderItemPayload> Items);

public sealed record PaymentFailedPayload(
    Guid OrderId,
    Guid PaymentId,
    string FailureReason);

public sealed record PaymentRefundedPayload(
    Guid OrderId,
    Guid PaymentId,
    decimal RefundedAmount,
    string TriggeredByEvent);
