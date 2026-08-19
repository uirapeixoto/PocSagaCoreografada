using Shipping.Domain.Aggregates;

namespace Shipping.Application.Common;

public interface IShipmentRepository
{
    void Add(Shipment shipment);

    Task<Shipment?> GetByOrderIdAsync(Guid orderId, CancellationToken ct);

    Task SaveChangesAsync(CancellationToken ct);
}
