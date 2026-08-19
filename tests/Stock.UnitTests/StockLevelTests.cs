using FluentAssertions;
using Stock.Domain.Aggregates;

namespace Stock.UnitTests;

public class StockLevelTests
{
    [Fact]
    public void TryReserve_succeeds_when_quantity_available()
    {
        var level = StockLevel.Create("SKU-001", 10);

        var reserved = level.TryReserve(5);

        reserved.Should().BeTrue();
        level.AvailableQuantity.Should().Be(5);
    }

    [Fact]
    public void TryReserve_fails_when_insufficient_quantity()
    {
        var level = StockLevel.Create("SKU-001", 2);

        var reserved = level.TryReserve(5);

        reserved.Should().BeFalse();
        level.AvailableQuantity.Should().Be(2);
    }
}
