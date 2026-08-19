using FluentAssertions;
using NSubstitute;
using Shared.Contracts.Common;
using Shared.Infrastructure.Idempotency;
using Shared.Infrastructure.Outbox;
using Shipping.Application.Commands.ScheduleShipment;
using Shipping.Application.Common;

namespace Shipping.UnitTests;

public class ScheduleShipmentCommandHandlerTests
{
    [Fact]
    public async Task Handle_persists_shipment_and_publishes_ShipmentScheduled()
    {
        var shipments = Substitute.For<IShipmentRepository>();
        var outbox = Substitute.For<IOutboxRepository>();
        var processedEvents = Substitute.For<IProcessedEventsRepository>();

        var handler = new ScheduleShipmentCommandHandler(shipments, outbox, processedEvents);
        var command = new ScheduleShipmentCommand(Guid.NewGuid(), "StockReserved", Guid.NewGuid(), "saga-1");

        await handler.Handle(command, CancellationToken.None);

        shipments.Received(1).Add(Arg.Any<Shipping.Domain.Aggregates.Shipment>());
        outbox.Received(1).Add(Arg.Is<OutboxMessage>(m => m.Topic == Topics.ShipmentScheduled));
        await processedEvents.Received(1).MarkAsProcessedAsync(command.EventId, command.EventType, Arg.Any<CancellationToken>());
    }
}
