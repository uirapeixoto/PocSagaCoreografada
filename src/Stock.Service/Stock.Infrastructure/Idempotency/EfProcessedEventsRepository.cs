using Microsoft.EntityFrameworkCore;
using Shared.Infrastructure.Idempotency;
using Stock.Infrastructure.Persistence;

namespace Stock.Infrastructure.Idempotency;

public sealed class EfProcessedEventsRepository(StockDbContext dbContext) : IProcessedEventsRepository
{
    public Task<bool> ExistsAsync(Guid eventId, CancellationToken ct) =>
        dbContext.ProcessedEvents.AnyAsync(e => e.EventId == eventId, ct);

    public async Task MarkAsProcessedAsync(Guid eventId, string eventType, CancellationToken ct)
    {
        dbContext.ProcessedEvents.Add(ProcessedEvent.Create(eventId, eventType));
        await dbContext.SaveChangesAsync(ct);
    }
}
