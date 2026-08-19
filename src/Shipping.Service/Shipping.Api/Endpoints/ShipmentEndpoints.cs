using MediatR;
using Shipping.Application.Queries.GetShipment;

namespace Shipping.Api.Endpoints;

public static class ShipmentEndpoints
{
    public static void MapShipmentEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/shipments/{orderId:guid}", async (Guid orderId, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetShipmentQuery(orderId), ct);
            return result is null ? Results.NotFound() : Results.Ok(result);
        }).WithTags("Shipments");

        app.MapGet("/health", () => Results.Ok(new { status = "healthy" })).WithTags("Health");
    }
}
