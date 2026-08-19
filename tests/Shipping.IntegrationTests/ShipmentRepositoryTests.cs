using FluentAssertions;
using Shipping.Domain.Aggregates;
using Shipping.Infrastructure.Persistence;

namespace Shipping.IntegrationTests;

[Trait("Category", "Integration")]
public sealed class ShipmentRepositoryTests : IClassFixture<ShippingDbContextFixture>
{
    private readonly ShippingDbContextFixture _fixture;

    public ShipmentRepositoryTests(ShippingDbContextFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Shipment_round_trips_through_postgres()
    {
        var repository = new ShipmentRepository(_fixture.DbContext);
        var orderId = Guid.NewGuid();
        var date = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5));
        var shipment = Shipment.CreateScheduled(orderId, date, "saga-1");

        repository.Add(shipment);
        await repository.SaveChangesAsync(CancellationToken.None);

        _fixture.DbContext.ChangeTracker.Clear();

        var reloaded = await repository.GetByOrderIdAsync(orderId, CancellationToken.None);

        reloaded.Should().NotBeNull();
        reloaded!.EstimatedDeliveryDate.Should().Be(date);
    }
}
