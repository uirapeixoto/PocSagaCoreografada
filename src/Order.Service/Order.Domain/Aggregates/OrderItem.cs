namespace Order.Domain.Aggregates;

public sealed class OrderItem
{
    public Guid Id { get; private init; }
    public Guid OrderId { get; private init; }
    public string Sku { get; private init; } = default!;
    public int Quantity { get; private init; }
    public decimal Price { get; private init; }

    private OrderItem() { }

    internal static OrderItem Create(Guid orderId, string sku, int quantity, decimal price) =>
        new()
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            Sku = sku,
            Quantity = quantity,
            Price = price
        };
}
