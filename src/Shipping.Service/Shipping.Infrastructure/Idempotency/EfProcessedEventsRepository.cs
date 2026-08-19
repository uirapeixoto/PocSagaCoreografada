using Microsoft.EntityFrameworkCore;
using Shared.Infrastructure.Idempotency;
using Shipping.Infrastructure.Persistence;

namespace Shipping.Infrastructure.Idempotency;

public sealed class EfProcessedEventsRepository(ShippingDbContext dbContext) : IProcessedEventsRepository
{
    public Task<bool> ExistsAsync(Guid eventId, CancellationToken ct) =>
        dbContext.ProcessedEvents.AnyAsync(e => e.EventId == eventId, ct);

    public async Task MarkAsProcessedAsync(Guid eventId, string eventType, CancellationToken ct)
    {
        dbContext.ProcessedEvents.Add(ProcessedEvent.Create(eventId, eventType));
        await dbContext.SaveChangesAsync(ct);
    }
}
