using Microsoft.EntityFrameworkCore;
using Shipping.Application.Common;
using Shipping.Domain.Aggregates;

namespace Shipping.Infrastructure.Persistence;

public sealed class ShipmentRepository(ShippingDbContext dbContext) : IShipmentRepository
{
    public void Add(Shipment shipment) => dbContext.Shipments.Add(shipment);

    public Task<Shipment?> GetByOrderIdAsync(Guid orderId, CancellationToken ct) =>
        dbContext.Shipments.FirstOrDefaultAsync(s => s.OrderId == orderId, ct);

    public Task SaveChangesAsync(CancellationToken ct) => dbContext.SaveChangesAsync(ct);
}
