using MediatR;
using Order.Application.Common;

namespace Order.Application.Queries.ListOrders;

public sealed class ListOrdersQueryHandler(IOrderRepository orders)
    : IRequestHandler<ListOrdersQuery, IReadOnlyList<OrderSummaryResult>>
{
    public async Task<IReadOnlyList<OrderSummaryResult>> Handle(ListOrdersQuery request, CancellationToken cancellationToken)
    {
        var result = await orders.ListAsync(request.Page, request.PageSize, cancellationToken);

        return result
            .Select(o => new OrderSummaryResult(o.OrderId, o.CustomerId, o.Status.ToString(), o.TotalAmount, o.CreatedAt))
            .ToList();
    }
}
