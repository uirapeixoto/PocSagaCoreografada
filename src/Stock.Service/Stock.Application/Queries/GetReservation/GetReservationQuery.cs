using MediatR;

namespace Stock.Application.Queries.GetReservation;

public sealed record GetReservationQuery(Guid OrderId) : IRequest<ReservationResult?>;

public sealed record ReservationResult(
    Guid ReservationId,
    Guid OrderId,
    string Status,
    string? RejectionReason,
    IReadOnlyList<ReservedItemResult> Items);

public sealed record ReservedItemResult(string Sku, int Quantity);
