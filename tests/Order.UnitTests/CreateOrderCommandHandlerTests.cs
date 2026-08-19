using FluentAssertions;
using NSubstitute;
using Order.Application.Commands.CreateOrder;
using Order.Application.Common;
using Shared.Infrastructure.Outbox;
using OrderAggregate = Order.Domain.Aggregates.Order;

namespace Order.UnitTests;

public class CreateOrderCommandHandlerTests
{
    [Fact]
    public async Task Handle_persists_order_and_enqueues_OrderCreated_on_outbox()
    {
        var orders = Substitute.For<IOrderRepository>();
        var outbox = Substitute.For<IOutboxRepository>();
        var handler = new CreateOrderCommandHandler(orders, outbox);

        var command = new CreateOrderCommand(
            Guid.NewGuid(),
            [new CreateOrderItem("SKU-001", 2, 59.90m)]);

        var result = await handler.Handle(command, CancellationToken.None);

        result.OrderId.Should().NotBeEmpty();
        orders.Received(1).Add(Arg.Any<OrderAggregate>());
        outbox.Received(1).Add(Arg.Any<OutboxMessage>());
        await orders.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
