using FluentAssertions;
using Shipping.Domain.Aggregates;
using Shipping.Domain.Enums;

namespace Shipping.UnitTests;

public class ShipmentTests
{
    [Fact]
    public void CreateScheduled_sets_status_and_delivery_date()
    {
        var date = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5));

        var shipment = Shipment.CreateScheduled(Guid.NewGuid(), date, "saga-1");

        shipment.Status.Should().Be(ShipmentStatus.Scheduled);
        shipment.EstimatedDeliveryDate.Should().Be(date);
    }

    [Fact]
    public void CreateFailed_sets_status_and_reason()
    {
        var shipment = Shipment.CreateFailed(Guid.NewGuid(), "CarrierUnavailable", "saga-1");

        shipment.Status.Should().Be(ShipmentStatus.Failed);
        shipment.FailureReason.Should().Be("CarrierUnavailable");
    }
}
