using MediatR;

namespace Order.Application.Queries.GetOrder;

public sealed record GetOrderQuery(Guid OrderId) : IRequest<OrderDetailsResult?>;

public sealed record OrderDetailsResult(
    Guid OrderId,
    Guid CustomerId,
    string Status,
    decimal TotalAmount,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
