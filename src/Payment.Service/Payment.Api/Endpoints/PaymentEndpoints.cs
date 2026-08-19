using MediatR;
using Payment.Application.Queries.GetPayment;

namespace Payment.Api.Endpoints;

public static class PaymentEndpoints
{
    public static void MapPaymentEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/payments/{orderId:guid}", async (Guid orderId, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetPaymentQuery(orderId), ct);
            return result is null ? Results.NotFound() : Results.Ok(result);
        }).WithTags("Payments");

        app.MapGet("/health", () => Results.Ok(new { status = "healthy" })).WithTags("Health");
    }
}
