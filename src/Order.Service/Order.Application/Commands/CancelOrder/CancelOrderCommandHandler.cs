using MediatR;
using Order.Application.Common;
using Shared.Contracts.Common;
using Shared.Contracts.Events;
using Shared.Infrastructure.Idempotency;
using Shared.Infrastructure.Outbox;

namespace Order.Application.Commands.CancelOrder;

public sealed class CancelOrderCommandHandler(
    IOrderRepository orders,
    IOutboxRepository outbox,
    IProcessedEventsRepository processedEvents) : IRequestHandler<CancelOrderCommand, Unit>
{
    public async Task<Unit> Handle(CancelOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(request.OrderId, cancellationToken)
            ?? throw new InvalidOperationException($"Pedido {request.OrderId} não encontrado.");

        order.Cancel();

        var payload = new OrderCancelledPayload(order.OrderId, request.Reason, request.CancelledBy);

        outbox.Enqueue(
            Topics.OrderCancelled,
            EventTypes.OrderCancelled,
            payload,
            order.CorrelationId,
            ServiceNames.Order,
            partitionKey: order.OrderId.ToString());

        await processedEvents.MarkAsProcessedAsync(request.EventId, request.EventType, cancellationToken);
        await orders.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
