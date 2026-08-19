using MediatR;
using Order.Application.Common;

namespace Order.Application.Queries.GetOrder;

public sealed class GetOrderQueryHandler(IOrderRepository orders)
    : IRequestHandler<GetOrderQuery, OrderDetailsResult?>
{
    public async Task<OrderDetailsResult?> Handle(GetOrderQuery request, CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(request.OrderId, cancellationToken);
        if (order is null)
            return null;

        return new OrderDetailsResult(
            order.OrderId,
            order.CustomerId,
            order.Status.ToString(),
            order.TotalAmount,
            order.CreatedAt,
            order.UpdatedAt);
    }
}
