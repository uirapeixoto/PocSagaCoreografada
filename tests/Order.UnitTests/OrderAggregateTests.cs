using FluentAssertions;
using Order.Domain.Enums;
using OrderAggregate = Order.Domain.Aggregates.Order;

namespace Order.UnitTests;

public class OrderAggregateTests
{
    [Fact]
    public void Create_computes_total_amount_from_items()
    {
        var order = OrderAggregate.Create(
            Guid.NewGuid(),
            [("SKU-001", 2, 59.90m), ("SKU-002", 1, 10m)]);

        order.TotalAmount.Should().Be(129.80m);
        order.Status.Should().Be(OrderStatus.Created);
        order.Items.Should().HaveCount(2);
    }

    [Fact]
    public void Create_throws_when_no_items()
    {
        var act = () => OrderAggregate.Create(Guid.NewGuid(), []);

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Cancel_moves_order_to_cancelled()
    {
        var order = OrderAggregate.Create(Guid.NewGuid(), [("SKU-001", 1, 10m)]);

        order.Cancel();

        order.Status.Should().Be(OrderStatus.Cancelled);
    }

    [Fact]
    public void Cancel_is_idempotent_once_completed()
    {
        var order = OrderAggregate.Create(Guid.NewGuid(), [("SKU-001", 1, 10m)]);
        order.Complete();

        order.Cancel();

        order.Status.Should().Be(OrderStatus.Completed);
    }
}
