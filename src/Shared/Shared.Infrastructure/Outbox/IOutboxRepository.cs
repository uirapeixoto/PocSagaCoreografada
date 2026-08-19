namespace Shared.Infrastructure.Outbox;

public interface IOutboxRepository
{
    void Add(OutboxMessage message);

    Task<IReadOnlyList<OutboxMessage>> GetPendingAsync(int batchSize, CancellationToken ct);

    Task MarkAsPublishedAsync(Guid id, CancellationToken ct);

    Task MarkAsFailedAsync(Guid id, string error, CancellationToken ct);
}
