using MediatR;
using Shared.Contracts.Common;
using Shared.Contracts.Events;
using Shared.Infrastructure.Idempotency;
using Shared.Infrastructure.Outbox;
using Shipping.Application.Common;
using Shipping.Domain.Aggregates;

namespace Shipping.Application.Commands.ScheduleShipment;

public sealed class ScheduleShipmentCommandHandler(
    IShipmentRepository shipments,
    IOutboxRepository outbox,
    IProcessedEventsRepository processedEvents) : IRequestHandler<ScheduleShipmentCommand, Unit>
{
    public async Task<Unit> Handle(ScheduleShipmentCommand request, CancellationToken cancellationToken)
    {
        var estimatedDeliveryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5));
        var shipment = Shipment.CreateScheduled(request.OrderId, estimatedDeliveryDate, request.CorrelationId);

        shipments.Add(shipment);

        outbox.Enqueue(
            Topics.ShipmentScheduled,
            EventTypes.ShipmentScheduled,
            new ShipmentScheduledPayload(shipment.OrderId, shipment.ShipmentId, estimatedDeliveryDate),
            request.CorrelationId,
            ServiceNames.Shipping,
            partitionKey: shipment.OrderId.ToString());

        await processedEvents.MarkAsProcessedAsync(request.EventId, request.EventType, cancellationToken);
        await shipments.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
