using Stock.Domain.Enums;

namespace Stock.Domain.Aggregates;

/// <summary>StockReservation aggregate — one per order. See docs/SDD.md §3.3.</summary>
public sealed class StockReservation
{
    private readonly List<ReservedItem> _items = [];

    public Guid ReservationId { get; private init; }
    public Guid OrderId { get; private init; }
    public IReadOnlyList<ReservedItem> Items => _items;
    public ReservationStatus Status { get; private init; }
    public string? RejectionReason { get; private init; }
    public string CorrelationId { get; private init; } = default!;
    public DateTimeOffset CreatedAt { get; private init; }

    private StockReservation() { }

    public static StockReservation CreateReserved(
        Guid orderId,
        IReadOnlyList<(string Sku, int Quantity)> items,
        string correlationId)
    {
        var reservationId = Guid.NewGuid();
        var reservation = new StockReservation
        {
            ReservationId = reservationId,
            OrderId = orderId,
            Status = ReservationStatus.Reserved,
            CorrelationId = correlationId,
            CreatedAt = DateTimeOffset.UtcNow
        };

        reservation._items.AddRange(items.Select(i => ReservedItem.Create(reservationId, i.Sku, i.Quantity)));
        return reservation;
    }

    public static StockReservation CreateRejected(Guid orderId, string reason, string correlationId) =>
        new()
        {
            ReservationId = Guid.NewGuid(),
            OrderId = orderId,
            Status = ReservationStatus.Rejected,
            RejectionReason = reason,
            CorrelationId = correlationId,
            CreatedAt = DateTimeOffset.UtcNow
        };
}
