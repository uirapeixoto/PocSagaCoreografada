using MediatR;

namespace Order.Application.Commands.CreateOrder;

public sealed record CreateOrderCommand(
    Guid CustomerId,
    IReadOnlyList<CreateOrderItem> Items) : IRequest<CreateOrderResult>;

public sealed record CreateOrderItem(string Sku, int Quantity, decimal Price);

public sealed record CreateOrderResult(Guid OrderId, string Status, string CorrelationId);
