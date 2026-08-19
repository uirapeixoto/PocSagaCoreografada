using System.Text.Json;
using SagaDashboard.Infrastructure.Persistence;

namespace SagaDashboard.Api.Endpoints;

public static class SagaEndpoints
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public static void MapSagaEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/sagas/{correlationId}", async (string correlationId, SagaProjectionRepository repository, CancellationToken ct) =>
        {
            var projection = await repository.GetByCorrelationIdAsync(correlationId, ct);
            return projection is null ? Results.NotFound() : Results.Ok(ToResponse(projection));
        }).WithTags("Sagas");

        app.MapGet("/sagas", async (Guid orderId, SagaProjectionRepository repository, CancellationToken ct) =>
        {
            var projection = await repository.GetByOrderIdAsync(orderId, ct);
            return projection is null ? Results.NotFound() : Results.Ok(ToResponse(projection));
        }).WithTags("Sagas");

        app.MapGet("/health", () => Results.Ok(new { status = "healthy" })).WithTags("Health");
    }

    private static object ToResponse(SagaStatusProjection projection) => new
    {
        correlationId = projection.CorrelationId,
        orderId = projection.OrderId,
        currentStep = projection.CurrentStep,
        status = projection.Status,
        eventsTimeline = JsonSerializer.Deserialize<object>(projection.EventsTimelineJson, SerializerOptions),
        updatedAt = projection.UpdatedAt
    };
}
