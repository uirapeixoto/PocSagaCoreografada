using FluentAssertions;
using Stock.Domain.Aggregates;
using Stock.Infrastructure.Persistence;

namespace Stock.IntegrationTests;

[Trait("Category", "Integration")]
public sealed class StockRepositoryTests : IClassFixture<StockDbContextFixture>
{
    private readonly StockDbContextFixture _fixture;

    public StockRepositoryTests(StockDbContextFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Reservation_with_items_round_trips_through_postgres()
    {
        var repository = new StockRepository(_fixture.DbContext);
        var orderId = Guid.NewGuid();
        var reservation = StockReservation.CreateReserved(orderId, [("SKU-001", 2)], "saga-1");

        repository.AddReservation(reservation);
        await repository.SaveChangesAsync(CancellationToken.None);

        _fixture.DbContext.ChangeTracker.Clear();

        var reloaded = await repository.GetReservationByOrderIdAsync(orderId, CancellationToken.None);

        reloaded.Should().NotBeNull();
        reloaded!.Items.Should().ContainSingle(i => i.Sku == "SKU-001" && i.Quantity == 2);
    }
}
