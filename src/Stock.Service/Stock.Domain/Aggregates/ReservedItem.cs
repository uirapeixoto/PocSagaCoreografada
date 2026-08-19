namespace Stock.Domain.Aggregates;

public sealed class ReservedItem
{
    public Guid Id { get; private init; }
    public Guid ReservationId { get; private init; }
    public string Sku { get; private init; } = default!;
    public int Quantity { get; private init; }

    private ReservedItem() { }

    internal static ReservedItem Create(Guid reservationId, string sku, int quantity) =>
        new()
        {
            Id = Guid.NewGuid(),
            ReservationId = reservationId,
            Sku = sku,
            Quantity = quantity
        };
}
