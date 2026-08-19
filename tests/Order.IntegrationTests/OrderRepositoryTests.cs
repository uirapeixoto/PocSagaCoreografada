using FluentAssertions;
using Order.Infrastructure.Persistence;
using OrderAggregate = Order.Domain.Aggregates.Order;

namespace Order.IntegrationTests;

[Trait("Category", "Integration")]
public sealed class OrderRepositoryTests : IClassFixture<OrderDbContextFixture>
{
    private readonly OrderDbContextFixture _fixture;

    public OrderRepositoryTests(OrderDbContextFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Order_with_items_round_trips_through_postgres()
    {
        var repository = new OrderRepository(_fixture.DbContext);
        var order = OrderAggregate.Create(Guid.NewGuid(), [("SKU-001", 2, 59.90m)]);

        repository.Add(order);
        await repository.SaveChangesAsync(CancellationToken.None);

        _fixture.DbContext.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(order.OrderId, CancellationToken.None);

        reloaded.Should().NotBeNull();
        reloaded!.Items.Should().ContainSingle(i => i.Sku == "SKU-001" && i.Quantity == 2);
        reloaded.TotalAmount.Should().Be(119.80m);
    }
}
