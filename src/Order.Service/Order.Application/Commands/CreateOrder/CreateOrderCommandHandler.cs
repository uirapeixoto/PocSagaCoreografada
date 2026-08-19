using MediatR;
using Order.Application.Common;
using Shared.Contracts.Common;
using Shared.Contracts.Events;
using Shared.Infrastructure.Outbox;
using OrderAggregate = Order.Domain.Aggregates.Order;

namespace Order.Application.Commands.CreateOrder;

/// <summary>
/// Creates the order and, in the same transaction (see docs/SDD.md §5), enqueues
/// OrderCreated on the outbox. The outbox publisher picks it up asynchronously.
/// </summary>
public sealed class CreateOrderCommandHandler(
    IOrderRepository orders,
    IOutboxRepository outbox) : IRequestHandler<CreateOrderCommand, CreateOrderResult>
{
    public async Task<CreateOrderResult> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        var order = OrderAggregate.Create(
            request.CustomerId,
            request.Items.Select(i => (i.Sku, i.Quantity, i.Price)).ToList());

        orders.Add(order);

        var payload = new OrderCreatedPayload(
            order.OrderId,
            order.CustomerId,
            order.Items.Select(i => new OrderItemPayload(i.Sku, i.Quantity, i.Price)).ToList(),
            order.TotalAmount);

        outbox.Enqueue(
            Topics.OrderCreated,
            EventTypes.OrderCreated,
            payload,
            order.CorrelationId,
            ServiceNames.Order,
            partitionKey: order.OrderId.ToString());

        await orders.SaveChangesAsync(cancellationToken);

        return new CreateOrderResult(order.OrderId, order.Status.ToString(), order.CorrelationId);
    }
}
