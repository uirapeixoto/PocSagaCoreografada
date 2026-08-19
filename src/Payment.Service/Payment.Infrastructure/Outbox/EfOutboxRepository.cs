using Microsoft.EntityFrameworkCore;
using Payment.Infrastructure.Persistence;
using Shared.Infrastructure.Outbox;

namespace Payment.Infrastructure.Outbox;

public sealed class EfOutboxRepository(PaymentDbContext dbContext) : IOutboxRepository
{
    public void Add(OutboxMessage message) => dbContext.OutboxMessages.Add(message);

    public async Task<IReadOnlyList<OutboxMessage>> GetPendingAsync(int batchSize, CancellationToken ct) =>
        await dbContext.OutboxMessages
            .Where(m => m.PublishedAt == null)
            .OrderBy(m => m.CreatedAt)
            .Take(batchSize)
            .ToListAsync(ct);

    public async Task MarkAsPublishedAsync(Guid id, CancellationToken ct)
    {
        var message = await dbContext.OutboxMessages.FindAsync([id], ct);
        if (message is null)
            return;

        message.PublishedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task MarkAsFailedAsync(Guid id, string error, CancellationToken ct)
    {
        var message = await dbContext.OutboxMessages.FindAsync([id], ct);
        if (message is null)
            return;

        message.AttemptCount++;
        message.LastError = error;
        await dbContext.SaveChangesAsync(ct);
    }
}
