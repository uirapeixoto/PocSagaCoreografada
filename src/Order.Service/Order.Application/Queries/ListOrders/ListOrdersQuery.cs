using MediatR;

namespace Order.Application.Queries.ListOrders;

public sealed record ListOrdersQuery(int Page, int PageSize) : IRequest<IReadOnlyList<OrderSummaryResult>>;

public sealed record OrderSummaryResult(
    Guid OrderId,
    Guid CustomerId,
    string Status,
    decimal TotalAmount,
    DateTimeOffset CreatedAt);
