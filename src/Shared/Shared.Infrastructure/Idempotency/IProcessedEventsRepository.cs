namespace Shared.Infrastructure.Idempotency;

public interface IProcessedEventsRepository
{
    Task<bool> ExistsAsync(Guid eventId, CancellationToken ct);

    Task MarkAsProcessedAsync(Guid eventId, string eventType, CancellationToken ct);
}
