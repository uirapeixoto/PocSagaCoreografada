using FluentAssertions;
using NSubstitute;
using Order.Application.Commands.CancelOrder;
using Order.Application.Common;
using Order.Domain.Enums;
using Shared.Contracts.Common;
using Shared.Infrastructure.Idempotency;
using Shared.Infrastructure.Outbox;
using OrderAggregate = Order.Domain.Aggregates.Order;

namespace Order.UnitTests;

public class CancelOrderCommandHandlerTests
{
    private static OrderAggregate BuildOrder() =>
        OrderAggregate.Create(Guid.NewGuid(), [("SKU-001", 1, 10m)]);

    [Theory]
    [InlineData("PaymentFailed")]
    [InlineData("PaymentRefunded")]
    [InlineData("ShipmentFailed")]
    public async Task Handle_cancels_order_and_publishes_OrderCancelled_regardless_of_trigger(string reason)
    {
        var order = BuildOrder();
        var orders = Substitute.For<IOrderRepository>();
        orders.GetByIdAsync(order.OrderId, Arg.Any<CancellationToken>()).Returns(order);
        var outbox = Substitute.For<IOutboxRepository>();
        var processedEvents = Substitute.For<IProcessedEventsRepository>();

        var handler = new CancelOrderCommandHandler(orders, outbox, processedEvents);
        var command = new CancelOrderCommand(
            Guid.NewGuid(), reason, order.OrderId, Reason: reason, CancelledBy: ServiceNames.Payment);

        await handler.Handle(command, CancellationToken.None);

        order.Status.Should().Be(OrderStatus.Cancelled);
        outbox.Received(1).Add(Arg.Is<OutboxMessage>(m => m.Topic == Topics.OrderCancelled));
        await processedEvents.Received(1).MarkAsProcessedAsync(command.EventId, command.EventType, Arg.Any<CancellationToken>());
        await orders.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_throws_when_order_not_found()
    {
        var orders = Substitute.For<IOrderRepository>();
        orders.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((OrderAggregate?)null);
        var outbox = Substitute.For<IOutboxRepository>();
        var processedEvents = Substitute.For<IProcessedEventsRepository>();

        var handler = new CancelOrderCommandHandler(orders, outbox, processedEvents);
        var command = new CancelOrderCommand(Guid.NewGuid(), "PaymentFailed", Guid.NewGuid(), "PaymentFailed", ServiceNames.Payment);

        var act = () => handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }
}
