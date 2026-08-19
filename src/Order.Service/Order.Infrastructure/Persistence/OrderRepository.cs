using Microsoft.EntityFrameworkCore;
using Order.Application.Common;
using OrderAggregate = Order.Domain.Aggregates.Order;

namespace Order.Infrastructure.Persistence;

public sealed class OrderRepository(OrderDbContext dbContext) : IOrderRepository
{
    public void Add(OrderAggregate order) => dbContext.Orders.Add(order);

    public Task<OrderAggregate?> GetByIdAsync(Guid orderId, CancellationToken ct) =>
        dbContext.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.OrderId == orderId, ct);

    public async Task<IReadOnlyList<OrderAggregate>> ListAsync(int page, int pageSize, CancellationToken ct) =>
        await dbContext.Orders
            .OrderByDescending(o => o.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

    public Task SaveChangesAsync(CancellationToken ct) => dbContext.SaveChangesAsync(ct);
}
