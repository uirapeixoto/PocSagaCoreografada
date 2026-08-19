using MediatR;
using Order.Api.Contracts;
using Order.Application.Commands.CreateOrder;
using Order.Application.Queries.GetOrder;
using Order.Application.Queries.ListOrders;

namespace Order.Api.Endpoints;

public static class OrderEndpoints
{
    public static void MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/orders").WithTags("Orders");

        group.MapPost("/", async (CreateOrderRequest request, ISender sender, CancellationToken ct) =>
        {
            var command = new CreateOrderCommand(
                request.CustomerId,
                request.Items.Select(i => new CreateOrderItem(i.Sku, i.Quantity, i.Price)).ToList());

            var result = await sender.Send(command, ct);
            return Results.Created($"/orders/{result.OrderId}", result);
        });

        group.MapGet("/{orderId:guid}", async (Guid orderId, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetOrderQuery(orderId), ct);
            return result is null ? Results.NotFound() : Results.Ok(result);
        });

        group.MapGet("/", async (ISender sender, CancellationToken ct, int page = 1, int pageSize = 20) =>
        {
            var result = await sender.Send(new ListOrdersQuery(page, pageSize), ct);
            return Results.Ok(result);
        });

        app.MapGet("/health", () => Results.Ok(new { status = "healthy" })).WithTags("Health");
    }
}
