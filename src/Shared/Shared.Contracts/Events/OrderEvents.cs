namespace Shared.Contracts.Events;

public sealed record OrderCreatedPayload(
    Guid OrderId,
    Guid CustomerId,
    IReadOnlyList<OrderItemPayload> Items,
    decimal TotalAmount);

public sealed record OrderItemPayload(string Sku, int Quantity, decimal Price);

public sealed record OrderCancelledPayload(
    Guid OrderId,
    string Reason,
    string CancelledBy);
