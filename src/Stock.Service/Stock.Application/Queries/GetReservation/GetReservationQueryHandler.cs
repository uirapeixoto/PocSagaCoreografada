using MediatR;
using Stock.Application.Common;

namespace Stock.Application.Queries.GetReservation;

public sealed class GetReservationQueryHandler(IStockRepository stock)
    : IRequestHandler<GetReservationQuery, ReservationResult?>
{
    public async Task<ReservationResult?> Handle(GetReservationQuery request, CancellationToken cancellationToken)
    {
        var reservation = await stock.GetReservationByOrderIdAsync(request.OrderId, cancellationToken);
        if (reservation is null)
            return null;

        return new ReservationResult(
            reservation.ReservationId,
            reservation.OrderId,
            reservation.Status.ToString(),
            reservation.RejectionReason,
            reservation.Items.Select(i => new ReservedItemResult(i.Sku, i.Quantity)).ToList());
    }
}
