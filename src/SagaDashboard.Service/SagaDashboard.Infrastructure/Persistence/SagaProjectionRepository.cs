using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace SagaDashboard.Infrastructure.Persistence;

public sealed record TimelineEntry(string EventType, DateTimeOffset OccurredAt, string SourceService);

public sealed class SagaProjectionRepository(SagaDashboardDbContext dbContext)
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public async Task ApplyEventAsync(
        string correlationId,
        Guid orderId,
        string eventType,
        DateTimeOffset occurredAt,
        string sourceService,
        CancellationToken ct)
    {
        var projection = await dbContext.SagaStatuses.FirstOrDefaultAsync(s => s.CorrelationId == correlationId, ct);

        var timeline = projection is null
            ? new List<TimelineEntry>()
            : JsonSerializer.Deserialize<List<TimelineEntry>>(projection.EventsTimelineJson, SerializerOptions) ?? [];

        timeline.Add(new TimelineEntry(eventType, occurredAt, sourceService));
        var timelineJson = JsonSerializer.Serialize(timeline, SerializerOptions);

        if (projection is null)
        {
            dbContext.SagaStatuses.Add(SagaStatusProjection.Create(correlationId, orderId, eventType, timelineJson));
        }
        else
        {
            projection.Apply(eventType, timelineJson);
        }

        await dbContext.SaveChangesAsync(ct);
    }

    public Task<SagaStatusProjection?> GetByCorrelationIdAsync(string correlationId, CancellationToken ct) =>
        dbContext.SagaStatuses.FirstOrDefaultAsync(s => s.CorrelationId == correlationId, ct);

    public Task<SagaStatusProjection?> GetByOrderIdAsync(Guid orderId, CancellationToken ct) =>
        dbContext.SagaStatuses.FirstOrDefaultAsync(s => s.OrderId == orderId, ct);
}
