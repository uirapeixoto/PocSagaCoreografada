namespace Shared.Contracts.Events;

public sealed record StockReservedPayload(
    Guid OrderId,
    Guid ReservationId,
    IReadOnlyList<ReservedItemPayload> Items);

public sealed record ReservedItemPayload(string Sku, int Quantity);

public sealed record StockRejectedPayload(
    Guid OrderId,
    string RejectionReason,
    IReadOnlyList<string> UnavailableSkus);
