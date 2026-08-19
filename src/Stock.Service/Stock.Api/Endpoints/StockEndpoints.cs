using MediatR;
using Stock.Api.Contracts;
using Stock.Application.Commands.ReserveStock;
using Stock.Application.Queries.GetReservation;
using Stock.Application.Queries.GetStockLevel;

namespace Stock.Api.Endpoints;

public static class StockEndpoints
{
    public static void MapStockEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/stock/{sku}", async (string sku, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetStockLevelQuery(sku), ct);
            return result is null ? Results.NotFound() : Results.Ok(result);
        }).WithTags("Stock");

        app.MapPut("/stock/{sku}", async (string sku, SetStockLevelRequest request, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new SetStockLevelCommand(sku, request.AvailableQuantity), ct);
            return Results.Ok();
        }).WithTags("Stock");

        app.MapGet("/reservations/{orderId:guid}", async (Guid orderId, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetReservationQuery(orderId), ct);
            return result is null ? Results.NotFound() : Results.Ok(result);
        }).WithTags("Reservations");

        app.MapGet("/health", () => Results.Ok(new { status = "healthy" })).WithTags("Health");
    }
}
