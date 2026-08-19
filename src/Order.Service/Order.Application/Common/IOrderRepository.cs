using OrderAggregate = Order.Domain.Aggregates.Order;

namespace Order.Application.Common;

public interface IOrderRepository
{
    void Add(OrderAggregate order);

    Task<OrderAggregate?> GetByIdAsync(Guid orderId, CancellationToken ct);

    Task<IReadOnlyList<OrderAggregate>> ListAsync(int page, int pageSize, CancellationToken ct);

    Task SaveChangesAsync(CancellationToken ct);
}
