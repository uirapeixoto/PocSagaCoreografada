using MediatR;
using Shipping.Application.Common;

namespace Shipping.Application.Queries.GetShipment;

public sealed class GetShipmentQueryHandler(IShipmentRepository shipments)
    : IRequestHandler<GetShipmentQuery, ShipmentDetailsResult?>
{
    public async Task<ShipmentDetailsResult?> Handle(GetShipmentQuery request, CancellationToken cancellationToken)
    {
        var shipment = await shipments.GetByOrderIdAsync(request.OrderId, cancellationToken);
        if (shipment is null)
            return null;

        return new ShipmentDetailsResult(
            shipment.ShipmentId,
            shipment.OrderId,
            shipment.Status.ToString(),
            shipment.EstimatedDeliveryDate,
            shipment.FailureReason);
    }
}
