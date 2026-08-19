using Order.Domain.Enums;

namespace Order.Domain.Aggregates;

/// <summary>
/// Order aggregate. See docs/SDD.md §3.1 for the state model:
/// Created -> Cancelled (via PaymentRefunded/ShipmentFailed) or Created -> Completed (via ShipmentScheduled).
/// </summary>
public sealed class Order
{
    private readonly List<OrderItem> _items = [];

    public Guid OrderId { get; private init; }
    public Guid CustomerId { get; private init; }
    public IReadOnlyList<OrderItem> Items => _items;
    public decimal TotalAmount { get; private init; }
    public OrderStatus Status { get; private set; }
    public string CorrelationId { get; private init; } = default!;
    public DateTimeOffset CreatedAt { get; private init; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private Order() { }

    public static Order Create(Guid customerId, IReadOnlyList<(string Sku, int Quantity, decimal Price)> items)
    {
        if (items.Count == 0)
            throw new InvalidOperationException("Um pedido precisa de ao menos um item.");

        var orderId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var order = new Order
        {
            OrderId = orderId,
            CustomerId = customerId,
            TotalAmount = items.Sum(i => i.Price * i.Quantity),
            Status = OrderStatus.Created,
            CorrelationId = $"saga-{Guid.NewGuid():N}-order-{orderId:N}",
            CreatedAt = now,
            UpdatedAt = now
        };

        order._items.AddRange(items.Select(i => OrderItem.Create(orderId, i.Sku, i.Quantity, i.Price)));

        return order;
    }

    public void Cancel()
    {
        if (Status != OrderStatus.Created)
            return;

        Status = OrderStatus.Cancelled;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Complete()
    {
        if (Status != OrderStatus.Created)
            return;

        Status = OrderStatus.Completed;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
